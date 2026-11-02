using System.Windows.Interop;
using Microsoft.Extensions.Logging;
using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;
using Overpane.Platform.Hotkeys;

namespace Overpane.App.Shell.Hotkeys;

/// <summary>Why a bound hotkey is not active.</summary>
internal enum HotkeyFailureReason
{
    /// <summary>Another application already owns the chord (ERROR_HOTKEY_ALREADY_REGISTERED).</summary>
    UsedByAnotherApp,

    /// <summary>Another Overpane action already uses the chord; the first one keeps it.</summary>
    DuplicateBinding,

    /// <summary>The chord cannot be a global hotkey (needs a modifier unless it is a function key).</summary>
    InvalidChord,

    /// <summary>Windows refused the registration for another reason.</summary>
    Failed,
}

/// <summary>A bound hotkey that is not currently registered, with a user-facing explanation (SHELL-032).</summary>
internal sealed record HotkeyRegistrationFailure(
    HotkeyAction Action,
    KeyChord Chord,
    HotkeyFailureReason Reason,
    HotkeyAction? ConflictsWith = null,
    int Win32Error = 0)
{
    /// <summary>Short message shown next to the binding.</summary>
    public string Message => Reason switch
    {
        HotkeyFailureReason.UsedByAnotherApp => $"{Chord} is already in use by another app.",
        HotkeyFailureReason.DuplicateBinding when ConflictsWith is { } other =>
            $"{Chord} is also assigned to “{HotkeyCatalog.Get(other).Name}”.",
        HotkeyFailureReason.InvalidChord => $"{Chord} can't be a global shortcut. Add Ctrl, Alt, Shift or Win.",
        _ => $"{Chord} could not be registered (Windows error {Win32Error}).",
    };
}

/// <summary>Raised when a registered global hotkey is pressed.</summary>
internal sealed class HotkeyPressedEventArgs(HotkeyAction action) : EventArgs
{
    /// <summary>The action bound to the pressed chord.</summary>
    public HotkeyAction Action { get; } = action;
}

/// <summary>
/// Registers the global hotkeys from settings on a message-only window owned by the UI thread (SHELL-030/031) and
/// keeps them in sync with live settings changes (SHELL-073). Only bindings whose chord changed are re-registered;
/// failed ones are retried on every sync. Must be created, started and used on the UI thread.
/// </summary>
internal sealed class HotkeyService(SettingsService settings, ILogger<HotkeyService> logger) : IDisposable
{
    private const int HwndMessage = -3; // HWND_MESSAGE: message-only window, never visible

    private readonly Dictionary<HotkeyAction, KeyChord> _registered = [];
    private readonly Dictionary<HotkeyAction, HotkeyRegistrationFailure> _failures = [];
    private HwndSource? _window;
    private int _suspendCount;
    private bool _changedWhileSuspended;

    /// <summary>A registered hotkey was pressed (not raised while suspended or suppressed).</summary>
    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    /// <summary>The set of registered hotkeys or failures may have changed (after every sync).</summary>
    public event EventHandler? RegistrationsChanged;

    /// <summary>Bound hotkeys that are not active, by action.</summary>
    public IReadOnlyDictionary<HotkeyAction, HotkeyRegistrationFailure> Failures => _failures;

    /// <summary>True while hotkeys are temporarily released (e.g. the user is capturing a new chord).</summary>
    public bool IsSuspended => _suspendCount > 0;

    /// <summary>
    /// SHELL-034 hook: when this returns true, presses are swallowed and ignored. Game-mode detection (SHELL-055, M5)
    /// sets it; null means never suppressed.
    /// </summary>
    public Func<bool>? IsSuppressed { get; set; }

    /// <summary>Creates the message window and registers every bound hotkey.</summary>
    public void Start()
    {
        if (_window is not null)
        {
            return;
        }

        _window = new HwndSource(new HwndSourceParameters("Overpane.Hotkeys") { ParentWindow = HwndMessage, WindowStyle = 0 });
        _window.AddHook(WndProc);
        settings.Changed += OnSettingsChanged;
        Sync(logSummary: true);
    }

    /// <summary>
    /// Releases all hotkeys so the chords reach the focused window, e.g. while a <c>HotkeyCaptureBox</c> records a new
    /// chord. Calls nest; every <see cref="Suspend"/> needs a matching <see cref="Resume"/>.
    /// </summary>
    public void Suspend()
    {
        if (_suspendCount++ == 0)
        {
            UnregisterAll();
            logger.LogDebug("Hotkeys suspended");
        }
    }

    /// <summary>Re-registers hotkeys after the last matching <see cref="Suspend"/>.</summary>
    public void Resume()
    {
        if (_suspendCount == 0)
        {
            return;
        }

        if (--_suspendCount == 0)
        {
            logger.LogDebug("Hotkeys resumed");
            Sync(logSummary: _changedWhileSuspended);
            _changedWhileSuspended = false;
        }
    }

    public void Dispose()
    {
        settings.Changed -= OnSettingsChanged;
        UnregisterAll();
        if (_window is not null)
        {
            _window.RemoveHook(WndProc);
            _window.Dispose();
            _window = null;
        }
    }

    private static int IdFor(HotkeyAction action) => (int)action + 1;

    private static HotkeyAction ActionFor(int id) => (HotkeyAction)(id - 1);

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (_window is null)
        {
            return;
        }

        // Every settings change retries failed registrations, but only a change to the bindings themselves is worth
        // a summary line: the ChatGPT Glass window saves zoom and placement often.
        var hotkeysChanged = !e.Previous.Hotkeys.Available().SequenceEqual(e.Current.Hotkeys.Available());
        if (_window.Dispatcher.CheckAccess())
        {
            ApplySettingsChange(hotkeysChanged);
        }
        else
        {
            _window.Dispatcher.InvokeAsync(() => ApplySettingsChange(hotkeysChanged));
        }
    }

    private void ApplySettingsChange(bool hotkeysChanged)
    {
        if (IsSuspended)
        {
            _changedWhileSuspended |= hotkeysChanged; // applied (and summarized) on the matching Resume
            return;
        }

        Sync(logSummary: hotkeysChanged);
    }

    /// <summary>
    /// Brings registrations in line with the current settings. Individual (un)registrations log at Debug because
    /// suspend/resume cycles repeat them; <paramref name="logSummary"/> adds one Information line for real changes.
    /// </summary>
    private void Sync(bool logSummary)
    {
        if (_window is null || IsSuspended)
        {
            return;
        }

        // Actions this build does not implement never claim a chord other apps may need.
        var desired = settings.Current.Hotkeys.Available().ToList();

        // Release registrations whose chord changed or was cleared.
        foreach (var (action, chord) in desired)
        {
            if (_registered.TryGetValue(action, out var current) && current != chord)
            {
                Unregister(action);
            }
        }

        // Chords Overpane already holds keep their owner; later duplicates are reported, not registered.
        var claimed = _registered.ToDictionary(pair => pair.Value, pair => pair.Key);

        foreach (var (action, chord) in desired)
        {
            if (chord.IsNone || _registered.ContainsKey(action))
            {
                _failures.Remove(action);
                continue;
            }

            if (!chord.IsValidGlobalHotkey)
            {
                SetFailure(new HotkeyRegistrationFailure(action, chord, HotkeyFailureReason.InvalidChord));
                continue;
            }

            if (claimed.TryGetValue(chord, out var owner))
            {
                SetFailure(new HotkeyRegistrationFailure(action, chord, HotkeyFailureReason.DuplicateBinding, owner));
                continue;
            }

            var result = HotkeyNative.Register(_window.Handle, IdFor(action), chord);
            if (result.Succeeded)
            {
                _registered[action] = chord;
                claimed[chord] = action;
                _failures.Remove(action);
                logger.LogDebug("Registered hotkey {Chord} for {Action}", chord, action);
            }
            else
            {
                var reason = result.Status == HotkeyRegistrationStatus.AlreadyRegistered
                    ? HotkeyFailureReason.UsedByAnotherApp
                    : HotkeyFailureReason.Failed;
                SetFailure(new HotkeyRegistrationFailure(action, chord, reason, Win32Error: result.Win32Error));
            }
        }

        if (logSummary)
        {
            logger.LogInformation(
                "Hotkeys active: {Active}; unavailable: {Unavailable}",
                _registered.Count == 0 ? "none" : string.Join(", ", _registered.Select(p => $"{p.Value} -> {p.Key}")),
                _failures.Count == 0 ? "none" : string.Join(", ", _failures.Values.Select(f => $"{f.Chord} -> {f.Action} ({f.Reason})")));
        }

        RegistrationsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SetFailure(HotkeyRegistrationFailure failure)
    {
        if (_failures.TryGetValue(failure.Action, out var existing) && existing == failure)
        {
            return;
        }

        _failures[failure.Action] = failure;
        logger.LogWarning("Hotkey {Chord} for {Action} is not active: {Reason} (Win32 error {Error})",
            failure.Chord, failure.Action, failure.Reason, failure.Win32Error);
    }

    private void Unregister(HotkeyAction action)
    {
        if (_window is not null && _registered.Remove(action, out var chord))
        {
            HotkeyNative.Unregister(_window.Handle, IdFor(action));
            logger.LogDebug("Unregistered hotkey {Chord} for {Action}", chord, action);
        }
    }

    private void UnregisterAll()
    {
        foreach (var action in _registered.Keys.ToList())
        {
            Unregister(action);
        }
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg != HotkeyNative.WmHotkey)
        {
            return 0;
        }

        handled = true;
        var action = ActionFor((int)wParam);
        if (IsSuspended || !_registered.ContainsKey(action))
        {
            return 0;
        }

        if (IsSuppressed?.Invoke() == true)
        {
            logger.LogDebug("Hotkey for {Action} suppressed", action);
            return 0;
        }

        logger.LogInformation("Hotkey pressed: {Action}", action);
        HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs(action));
        return 0;
    }
}

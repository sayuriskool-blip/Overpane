using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Overpane.Core.Windows;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Accessibility;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Overpane.Platform.Windows;

/// <summary>A normalized window event from <see cref="WindowTracker"/>.</summary>
/// <param name="handle">The top-level window, or 0 for <see cref="TrackerEventKind.ZOrderChanged"/> of the whole stack.</param>
/// <param name="kind">What happened.</param>
public sealed class WindowEventArgs(nint handle, TrackerEventKind kind) : EventArgs
{
    /// <summary>The top-level window the event is about (0 only for a global z-order change).</summary>
    public nint Handle { get; } = handle;

    /// <summary>What happened.</summary>
    public TrackerEventKind Kind { get; } = kind;
}

/// <summary>
/// System-wide, event-driven tracking of top-level windows (SHELL-003), built on out-of-context
/// <c>SetWinEventHook</c>s over the minimal ranges in <see cref="WinEventIds.HookRanges"/>.
/// <para>
/// Threading: <see cref="Start"/> must be called on a thread that runs a message loop (the app uses the WPF UI
/// thread). Out-of-context WinEvents and the coalescing timer are delivered through that loop, so
/// <see cref="WindowEvent"/> is raised on that thread, and <see cref="Dispose"/> must be called there too.
/// </para>
/// <para>
/// Only cheap work happens per event. Location changes are coalesced per window and flushed at most once per
/// coalescing interval; any other event for a window first flushes that window's pending location change, so each
/// window's events stay in order. Destroy events arrive after the HWND is already gone, so they are reported for
/// windows the tracker has seen before (or registered with <see cref="Observe"/>).
/// </para>
/// </summary>
public sealed class WindowTracker : IDisposable
{
    /// <summary>Default location-change coalescing interval (one 60 Hz frame).</summary>
    public static readonly TimeSpan DefaultCoalescingInterval = TimeSpan.FromMilliseconds(16);

    private const uint WinEventOutOfContext = 0x0000;
    private const uint WinEventSkipOwnProcess = 0x0002;

    private readonly ILogger _logger;
    private readonly bool _skipOwnProcess;
    private readonly uint _coalescingIntervalMs;
    private readonly LocationChangeCoalescer _locations = new();
    private readonly HashSet<nint> _knownWindows = [];
    private readonly List<UnhookWinEventSafeHandle> _hooks = [];

    // Delegates handed to native code must stay rooted for the tracker's lifetime.
    private readonly WINEVENTPROC _winEventProc;
    private readonly TIMERPROC _timerProc;

    private nint _desktopWindow;
    private nuint _timerId;
    private bool _globalZOrderPending;
    private int _threadId;
    private bool _disposed;

    /// <param name="logger">Receives subscriber exceptions (they must never unwind into native code).</param>
    /// <param name="skipOwnProcess">Ignore Overpane's own windows (<c>WINEVENT_SKIPOWNPROCESS</c>). Tests turn this off.</param>
    /// <param name="locationCoalescingInterval">Flush interval for location changes; default <see cref="DefaultCoalescingInterval"/>.</param>
    public WindowTracker(ILogger? logger = null, bool skipOwnProcess = true, TimeSpan? locationCoalescingInterval = null)
    {
        _logger = logger ?? NullLogger.Instance;
        _skipOwnProcess = skipOwnProcess;
        var interval = locationCoalescingInterval ?? DefaultCoalescingInterval;
        _coalescingIntervalMs = (uint)Math.Clamp(interval.TotalMilliseconds, 1, 1000);
        _winEventProc = OnWinEvent;
        _timerProc = OnFlushTimer;
    }

    /// <summary>Raised on the tracker thread for every normalized top-level window event.</summary>
    public event EventHandler<WindowEventArgs>? WindowEvent;

    /// <summary>The foreground window as of the last <see cref="TrackerEventKind.Foreground"/> event (or at start).</summary>
    public nint CurrentForeground { get; private set; }

    /// <summary>True between <see cref="Start"/> and <see cref="Dispose"/>.</summary>
    public bool IsRunning => _threadId != 0 && !_disposed;

    /// <summary>Installs the hooks. Call on a thread with a message loop.</summary>
    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_threadId != 0)
        {
            throw new InvalidOperationException("The tracker is already started.");
        }

        _threadId = Environment.CurrentManagedThreadId;
        _desktopWindow = PInvoke.GetDesktopWindow();

        var flags = WinEventOutOfContext | (_skipOwnProcess ? WinEventSkipOwnProcess : 0);
        foreach (var (min, max) in WinEventIds.HookRanges)
        {
            var hook = PInvoke.SetWinEventHook(min, max, null, _winEventProc, 0, 0, flags);
            if (hook.IsInvalid)
            {
                hook.Dispose();
                DisposeHooks();
                _threadId = 0;
                throw new InvalidOperationException($"SetWinEventHook failed for events 0x{min:X4}-0x{max:X4}.");
            }

            _hooks.Add(hook);
        }

        CurrentForeground = PInvoke.GetForegroundWindow();
        if (CurrentForeground != 0)
        {
            _knownWindows.Add(CurrentForeground);
        }

        _logger.LogDebug("Window tracker started with {HookCount} hooks (skip own process: {Skip})", _hooks.Count, _skipOwnProcess);
    }

    /// <summary>
    /// Guarantees a <see cref="TrackerEventKind.Destroyed"/> event for <paramref name="hwnd"/> even if the tracker has
    /// not seen any other event for it yet. Features call this when they start acting on a window.
    /// </summary>
    public void Observe(nint hwnd)
    {
        VerifyThread();
        if (hwnd != 0)
        {
            _knownWindows.Add(hwnd);
        }
    }

    /// <summary>Removes the hooks and the flush timer. Call on the tracker thread.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_threadId != 0)
        {
            VerifyThread();
        }

        _disposed = true;
        StopTimer();
        DisposeHooks();
        _knownWindows.Clear();
    }

    private void OnWinEvent(HWINEVENTHOOK hook, uint eventId, HWND hwnd, int objectId, int childId, uint eventThread, uint eventTime)
    {
        try
        {
            HandleWinEvent(eventId, hwnd, objectId, childId);
        }
#pragma warning disable CA1031 // An exception unwinding into the native WinEvent dispatcher would terminate the process.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Window event handler failed (event 0x{EventId:X4}, hwnd 0x{Hwnd:X})", eventId, (nint)hwnd);
        }
    }

    private void HandleWinEvent(uint eventId, HWND hwnd, int objectId, int childId)
    {
        if (_disposed)
        {
            return;
        }

        var handle = (nint)hwnd;
        if (WinEventNormalizer.Normalize(eventId, handle, objectId, childId) is not { } kind)
        {
            return;
        }

        if (kind == TrackerEventKind.ZOrderChanged && objectId == WinEventIds.ObjIdClient)
        {
            // Children of the desktop were reordered: the top-level stack changed. Reorders inside an app are ignored.
            if (handle == _desktopWindow)
            {
                _globalZOrderPending = true;
                StartTimer();
            }

            return;
        }

        if (kind == TrackerEventKind.Destroyed)
        {
            _locations.TryTake(handle);
            if (_knownWindows.Remove(handle))
            {
                Raise(handle, kind);
            }

            return;
        }

        if (!WindowInspector.IsRootWindow(handle))
        {
            // Child windows, or windows already destroyed (their Hidden event is followed by Destroyed).
            return;
        }

        _knownWindows.Add(handle);

        if (kind == TrackerEventKind.LocationChanged)
        {
            if (_locations.Add(handle))
            {
                StartTimer();
            }

            return;
        }

        if (_locations.TryTake(handle))
        {
            Raise(handle, TrackerEventKind.LocationChanged);
        }

        if (kind == TrackerEventKind.Foreground)
        {
            CurrentForeground = handle;
        }

        Raise(handle, kind);
    }

    private void OnFlushTimer(HWND hwnd, uint message, nuint timerId, uint tickCount)
    {
        try
        {
            StopTimer();
            if (_disposed)
            {
                return;
            }

            foreach (var handle in _locations.Drain())
            {
                if (PInvoke.IsWindow((HWND)handle))
                {
                    Raise(handle, TrackerEventKind.LocationChanged);
                }
            }

            if (_globalZOrderPending)
            {
                _globalZOrderPending = false;
                Raise(0, TrackerEventKind.ZOrderChanged);
            }
        }
#pragma warning disable CA1031 // See OnWinEvent: never unwind into native code.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Window tracker flush failed");
        }
    }

    private void Raise(nint handle, TrackerEventKind kind)
    {
        var handler = WindowEvent;
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(this, new WindowEventArgs(handle, kind));
        }
#pragma warning disable CA1031 // A failing subscriber must not stop other subscribers or kill the hook.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "WindowEvent subscriber failed for {Kind} on 0x{Hwnd:X}", kind, handle);
        }
    }

    private void StartTimer()
    {
        if (_timerId == 0)
        {
            _timerId = PInvoke.SetTimer(HWND.Null, 0, _coalescingIntervalMs, _timerProc);
        }
    }

    private void StopTimer()
    {
        if (_timerId != 0)
        {
            PInvoke.KillTimer(HWND.Null, _timerId);
            _timerId = 0;
        }
    }

    private void DisposeHooks()
    {
        foreach (var hook in _hooks)
        {
            hook.Dispose();
        }

        _hooks.Clear();
    }

    private void VerifyThread()
    {
        if (_threadId != 0 && Environment.CurrentManagedThreadId != _threadId)
        {
            throw new InvalidOperationException("WindowTracker must be used on the thread that called Start().");
        }
    }
}

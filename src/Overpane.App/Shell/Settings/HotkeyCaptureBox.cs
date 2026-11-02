using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Overpane.Core.Hotkeys;

namespace Overpane.App.Shell.Settings;

/// <summary>
/// Records a global hotkey chord (SHELL-032). Receiving focus (click or Tab) starts capturing; while capturing,
/// modifier-only presses are previewed and waited on, Esc cancels, Backspace/Delete clears, and the first valid chord
/// is committed via <see cref="ChordCaptured"/>. Committing or cancelling ends capture but keeps focus here (moving
/// focus could start capturing in the next box); Enter, Space or a click captures again. Tab/Shift+Tab always
/// navigate. Owners suspend global hotkeys between <see cref="CaptureStarted"/> and <see cref="CaptureEnded"/> so the
/// chord reaches this box.
/// </summary>
internal sealed class HotkeyCaptureBox : TextBox
{
    public static readonly DependencyProperty ChordProperty = DependencyProperty.Register(
        nameof(Chord),
        typeof(KeyChord),
        typeof(HotkeyCaptureBox),
        new PropertyMetadata(KeyChord.None, (d, _) => ((HotkeyCaptureBox)d).ShowCurrentChord()));

    private const string Prompt = "Press a shortcut…";
    private const string NeedsModifier = "Add Ctrl, Alt, Shift or Win";

    private bool _capturing;

    public HotkeyCaptureBox()
    {
        // Implicit styles are keyed by exact type; reuse the theme's TextBox style for this subclass.
        SetResourceReference(StyleProperty, typeof(TextBox));
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        IsUndoEnabled = false;
        Cursor = Cursors.Hand;
        MinWidth = 190;
        HorizontalContentAlignment = HorizontalAlignment.Center;
        ContextMenu = null;
        AutomationProperties.SetHelpText(
            this, "Press a key combination to assign it. Backspace removes the shortcut, Escape cancels, Enter records again.");
        ShowCurrentChord();
    }

    /// <summary>Capturing started; global hotkeys should be suspended.</summary>
    public event EventHandler? CaptureStarted;

    /// <summary>Capturing ended (committed, cancelled or focus lost); global hotkeys can resume.</summary>
    public event EventHandler? CaptureEnded;

    /// <summary>The user committed a chord (<see cref="KeyChord.None"/> when cleared).</summary>
    public event EventHandler<KeyChord>? ChordCaptured;

    /// <summary>The chord currently displayed.</summary>
    public KeyChord Chord
    {
        get => (KeyChord)GetValue(ChordProperty);
        set => SetValue(ChordProperty, value);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        BeginCapture();
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        EndCapture();
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (IsKeyboardFocused)
        {
            BeginCapture(); // focused but idle after a commit: a click records again
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!_capturing)
        {
            if (Keyboard.Modifiers == ModifierKeys.None && e.Key is Key.Enter or Key.Space)
            {
                e.Handled = true;
                BeginCapture();
                return;
            }

            if (Keyboard.Modifiers == ModifierKeys.None && e.Key is Key.Back or Key.Delete)
            {
                e.Handled = true;
                Commit(KeyChord.None);
                return;
            }

            base.OnPreviewKeyDown(e);
            return;
        }

        var key = RealKey(e);
        var modifiers = CurrentModifiers();

        if (key == Key.Tab && (modifiers & ~HotkeyModifiers.Shift) == HotkeyModifiers.None)
        {
            base.OnPreviewKeyDown(e); // keep keyboard navigation working (NFR-009)
            return;
        }

        e.Handled = true;

        if (modifiers == HotkeyModifiers.None && key == Key.Escape)
        {
            EndCapture();
            return;
        }

        if (modifiers == HotkeyModifiers.None && key is Key.Back or Key.Delete)
        {
            Commit(KeyChord.None);
            return;
        }

        if (IsModifierKey(key))
        {
            Text = ModifierPreview(modifiers);
            return;
        }

        var chord = new KeyChord(modifiers, KeyInterop.VirtualKeyFromKey(key));
        if (!chord.IsValidGlobalHotkey)
        {
            Text = NeedsModifier;
            return;
        }

        Commit(chord);
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        if (!_capturing)
        {
            base.OnPreviewKeyUp(e);
            return;
        }

        e.Handled = true;
        var modifiers = CurrentModifiers();
        if (Text != NeedsModifier || modifiers != HotkeyModifiers.None)
        {
            Text = modifiers == HotkeyModifiers.None ? Prompt : ModifierPreview(modifiers);
        }
    }

    private static Key RealKey(KeyEventArgs e) => e.Key switch
    {
        Key.System => e.SystemKey, // Alt combinations and F10 arrive as Key.System
        Key.ImeProcessed => e.ImeProcessedKey,
        Key.DeadCharProcessed => e.DeadCharProcessedKey,
        _ => e.Key,
    };

    private static HotkeyModifiers CurrentModifiers()
    {
        var wpf = Keyboard.Modifiers;
        var modifiers = HotkeyModifiers.None;
        if (wpf.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (wpf.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (wpf.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (wpf.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Win;
        }

        return modifiers;
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    private static string ModifierPreview(HotkeyModifiers modifiers)
    {
        var parts = new List<string>(5);
        if (modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (modifiers.HasFlag(HotkeyModifiers.Win))
        {
            parts.Add("Win");
        }

        parts.Add("…");
        return string.Join(" + ", parts);
    }

    private void Commit(KeyChord chord)
    {
        Chord = chord;
        ChordCaptured?.Invoke(this, chord); // owner saves while hotkeys are still suspended…
        EndCapture();                       // …so resuming registers the new binding once

    }

    private void BeginCapture()
    {
        if (_capturing)
        {
            return;
        }

        _capturing = true;
        Text = Prompt;
        CaptureStarted?.Invoke(this, EventArgs.Empty);
    }

    private void EndCapture()
    {
        if (!_capturing)
        {
            return;
        }

        _capturing = false;
        ShowCurrentChord();
        CaptureEnded?.Invoke(this, EventArgs.Empty);
    }

    private void ShowCurrentChord()
    {
        if (!_capturing)
        {
            Text = Chord.ToString();
        }
    }
}

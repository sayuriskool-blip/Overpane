using System.Runtime.InteropServices;
using Overpane.Core.Hotkeys;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Overpane.Platform.Hotkeys;

/// <summary>Outcome of a hotkey registration attempt.</summary>
public enum HotkeyRegistrationStatus
{
    /// <summary>The hotkey is registered.</summary>
    Registered,

    /// <summary>
    /// <c>ERROR_HOTKEY_ALREADY_REGISTERED</c>: another application (or another registration in this process) owns the chord.
    /// </summary>
    AlreadyRegistered,

    /// <summary>The chord is not a registrable global hotkey (see <see cref="KeyChord.IsValidGlobalHotkey"/>); nothing was attempted.</summary>
    InvalidChord,

    /// <summary>Registration failed for another reason; see <see cref="HotkeyRegistrationResult.Win32Error"/>.</summary>
    Failed,
}

/// <summary>Result of <see cref="HotkeyNative.Register"/>.</summary>
/// <param name="Status">Outcome.</param>
/// <param name="Win32Error">The Win32 error code when registration failed, otherwise 0.</param>
public readonly record struct HotkeyRegistrationResult(HotkeyRegistrationStatus Status, int Win32Error = 0)
{
    /// <summary>True when the hotkey is registered.</summary>
    public bool Succeeded => Status == HotkeyRegistrationStatus.Registered;
}

/// <summary>
/// Thin wrapper over <c>RegisterHotKey</c>/<c>UnregisterHotKey</c> (SHELL-030). Both must be called on the thread that
/// owns <c>hwnd</c>; <c>WM_HOTKEY</c> is then delivered to that window with <c>wParam</c> = id.
/// </summary>
public static class HotkeyNative
{
    /// <summary><c>WM_HOTKEY</c>.</summary>
    public const int WmHotkey = 0x0312;

    /// <summary>Highest id an application may use (ids 0x0000–0xBFFF).</summary>
    public const int MaxApplicationId = 0xBFFF;

    /// <summary><c>ERROR_HOTKEY_ALREADY_REGISTERED</c>.</summary>
    public const int ErrorHotkeyAlreadyRegistered = 1409;

    /// <summary>
    /// Registers <paramref name="chord"/> for <paramref name="hwnd"/> under <paramref name="id"/>, with auto-repeat suppressed
    /// (<c>MOD_NOREPEAT</c>) so holding the keys toggles a feature only once.
    /// </summary>
    public static HotkeyRegistrationResult Register(nint hwnd, int id, KeyChord chord)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, MaxApplicationId);

        if (!chord.IsValidGlobalHotkey)
        {
            return new HotkeyRegistrationResult(HotkeyRegistrationStatus.InvalidChord);
        }

        // HotkeyModifiers values are the Win32 MOD_* flags by design.
        var modifiers = (HOT_KEY_MODIFIERS)(uint)chord.Modifiers | HOT_KEY_MODIFIERS.MOD_NOREPEAT;
        if (PInvoke.RegisterHotKey((HWND)hwnd, id, modifiers, (uint)chord.VirtualKey))
        {
            return new HotkeyRegistrationResult(HotkeyRegistrationStatus.Registered);
        }

        var error = Marshal.GetLastPInvokeError();
        return new HotkeyRegistrationResult(
            error == ErrorHotkeyAlreadyRegistered ? HotkeyRegistrationStatus.AlreadyRegistered : HotkeyRegistrationStatus.Failed,
            error);
    }

    /// <summary>Unregisters the hotkey <paramref name="id"/> of <paramref name="hwnd"/>. Returns false if it was not registered.</summary>
    public static bool Unregister(nint hwnd, int id) => PInvoke.UnregisterHotKey((HWND)hwnd, id);
}

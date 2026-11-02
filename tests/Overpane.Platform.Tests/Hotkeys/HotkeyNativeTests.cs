using Overpane.Core.Hotkeys;
using Overpane.Platform.Hotkeys;

namespace Overpane.Platform.Tests.Hotkeys;

/// <summary>
/// Uses deliberately obscure chords so the tests do not collide with hotkeys of applications on the developer's machine.
/// RegisterHotKey must run on the window's own thread, hence <see cref="TestWindow.Invoke{T}"/>.
/// </summary>
public sealed class HotkeyNativeTests
{
    private static readonly KeyChord Obscure = KeyChord.Parse("Ctrl + Alt + Shift + F24");

    [Fact]
    public void Register_and_unregister_round_trip_SHELL_030()
    {
        using var window = new TestWindow(show: false);

        var result = window.Invoke(_ => HotkeyNative.Register(window.Handle, 1, Obscure));
        try
        {
            Assert.True(result.Succeeded, $"Registration failed: {result}");
        }
        finally
        {
            Assert.True(window.Invoke(_ => HotkeyNative.Unregister(window.Handle, 1)));
        }

        Assert.False(window.Invoke(_ => HotkeyNative.Unregister(window.Handle, 1)));
    }

    [Fact]
    public void Second_registration_of_same_chord_maps_error_1409_to_AlreadyRegistered_SHELL_032()
    {
        using var window = new TestWindow(show: false);
        var chord = KeyChord.Parse("Ctrl + Alt + Shift + F23");

        Assert.True(window.Invoke(_ => HotkeyNative.Register(window.Handle, 1, chord)).Succeeded);
        try
        {
            var second = window.Invoke(_ => HotkeyNative.Register(window.Handle, 2, chord));

            Assert.Equal(HotkeyRegistrationStatus.AlreadyRegistered, second.Status);
            Assert.Equal(HotkeyNative.ErrorHotkeyAlreadyRegistered, second.Win32Error);
        }
        finally
        {
            window.Invoke(_ => HotkeyNative.Unregister(window.Handle, 1));
        }
    }

    [Fact]
    public void Invalid_chord_is_rejected_without_calling_Windows()
    {
        var result = HotkeyNative.Register(0, 1, KeyChord.Parse("Z"));

        Assert.Equal(HotkeyRegistrationStatus.InvalidChord, result.Status);
        Assert.Equal(0, result.Win32Error);
    }
}

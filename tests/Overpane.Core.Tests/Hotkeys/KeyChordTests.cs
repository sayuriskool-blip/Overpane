using Overpane.Core.Hotkeys;

namespace Overpane.Core.Tests.Hotkeys;

public sealed class KeyChordTests
{
    [Theory]
    [InlineData("Alt + Z", HotkeyModifiers.Alt, 0x5A)]
    [InlineData("alt+q", HotkeyModifiers.Alt, 0x51)]
    [InlineData("Alt + 1", HotkeyModifiers.Alt, 0x31)]
    [InlineData("Ctrl + Shift + F5", HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x74)]
    [InlineData("Control+Win+PageUp", HotkeyModifiers.Control | HotkeyModifiers.Win, 0x21)]
    [InlineData("Ctrl + Alt + 0x7F", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x7F)]
    public void TryParse_accepts_valid_chords(string text, HotkeyModifiers modifiers, int virtualKey)
    {
        Assert.True(KeyChord.TryParse(text, out var chord));
        Assert.Equal(new KeyChord(modifiers, virtualKey), chord);
    }

    [Theory]
    [InlineData("None")]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParse_reads_unbound(string text)
    {
        Assert.True(KeyChord.TryParse(text, out var chord));
        Assert.True(chord.IsNone);
    }

    [Theory]
    [InlineData("Alt")]
    [InlineData("Alt + Z + X")]
    [InlineData("Alt + Alt + Z")]
    [InlineData("Alt + ")]
    [InlineData("Hyper + Z")]
    [InlineData("Alt + 0xZZ")]
    public void TryParse_rejects_invalid_chords(string text)
    {
        Assert.False(KeyChord.TryParse(text, out _));
    }

    [Fact]
    public void ToString_uses_canonical_modifier_order_and_spacing_SHELL_032()
    {
        var chord = new KeyChord(HotkeyModifiers.Win | HotkeyModifiers.Shift | HotkeyModifiers.Alt | HotkeyModifiers.Control, 0x5A);

        Assert.Equal("Ctrl + Alt + Shift + Win + Z", chord.ToString());
        Assert.Equal("None", KeyChord.None.ToString());
    }

    [Theory]
    [InlineData("Alt + Z")]
    [InlineData("Ctrl + Shift + F12")]
    [InlineData("Win + Num5")]
    [InlineData("Alt + `")]
    [InlineData("None")]
    public void Format_and_parse_round_trip(string text)
    {
        Assert.Equal(text, KeyChord.Parse(text).ToString());
    }

    [Theory]
    [InlineData("Alt + Z", true)]
    [InlineData("F9", true)]
    [InlineData("Z", false)]
    [InlineData("None", false)]
    public void IsValidGlobalHotkey_requires_modifier_unless_function_key(string text, bool expected)
    {
        Assert.Equal(expected, KeyChord.Parse(text).IsValidGlobalHotkey);
    }
}

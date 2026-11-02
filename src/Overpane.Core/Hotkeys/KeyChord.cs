using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Overpane.Core.Hotkeys;

/// <summary>Hotkey modifiers. Values match the Win32 <c>MOD_*</c> flags used by <c>RegisterHotKey</c>.</summary>
[Flags]
public enum HotkeyModifiers
{
    /// <summary>No modifier.</summary>
    None = 0,

    /// <summary>MOD_ALT.</summary>
    Alt = 0x1,

    /// <summary>MOD_CONTROL.</summary>
    Control = 0x2,

    /// <summary>MOD_SHIFT.</summary>
    Shift = 0x4,

    /// <summary>MOD_WIN.</summary>
    Win = 0x8,
}

/// <summary>
/// A global hotkey: modifiers plus one Win32 virtual-key code. <see cref="None"/> means "unbound".
/// Text form is the one shown in the UI and stored in settings, e.g. <c>"Ctrl + Alt + Z"</c> (SHELL-032).
/// </summary>
[JsonConverter(typeof(KeyChordJsonConverter))]
public readonly record struct KeyChord(HotkeyModifiers Modifiers, int VirtualKey)
{
    private const string NoneText = "None";

    private static readonly (HotkeyModifiers Flag, string Name)[] ModifierOrder =
    [
        (HotkeyModifiers.Control, "Ctrl"),
        (HotkeyModifiers.Alt, "Alt"),
        (HotkeyModifiers.Shift, "Shift"),
        (HotkeyModifiers.Win, "Win"),
    ];

    /// <summary>The unbound hotkey.</summary>
    public static KeyChord None => default;

    /// <summary>True when no key is bound.</summary>
    public bool IsNone => VirtualKey == 0;

    /// <summary>
    /// True when the chord can be registered as a global hotkey: a non-modifier key with at least one
    /// modifier, or a function key (F1–F24) on its own.
    /// </summary>
    public bool IsValidGlobalHotkey =>
        !IsNone && !VirtualKeys.IsModifierKey(VirtualKey) &&
        (Modifiers != HotkeyModifiers.None || VirtualKeys.IsFunctionKey(VirtualKey));

    /// <summary>Creates a chord from modifiers and a virtual-key code.</summary>
    public static KeyChord Create(HotkeyModifiers modifiers, int virtualKey) => new(modifiers, virtualKey);

    /// <summary>Formats as e.g. <c>"Alt + Z"</c>, or <c>"None"</c> when unbound.</summary>
    public override string ToString()
    {
        if (IsNone)
        {
            return NoneText;
        }

        var parts = new List<string>(5);
        foreach (var (flag, name) in ModifierOrder)
        {
            if (Modifiers.HasFlag(flag))
            {
                parts.Add(name);
            }
        }

        parts.Add(VirtualKeys.GetName(VirtualKey));
        return string.Join(" + ", parts);
    }

    /// <summary>
    /// Parses text such as <c>"Alt + Z"</c>, <c>"ctrl+shift+F5"</c> or <c>"None"</c>.
    /// Exactly one non-modifier key is required (unless the text is "None" or empty).
    /// </summary>
    public static bool TryParse(string? text, out KeyChord chord)
    {
        chord = None;
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Equals(NoneText, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var modifiers = HotkeyModifiers.None;
        int? key = null;
        foreach (var rawToken in text.Split('+'))
        {
            var token = rawToken.Trim();
            if (token.Length == 0)
            {
                return false;
            }

            var modifier = ParseModifier(token);
            if (modifier != HotkeyModifiers.None)
            {
                if (modifiers.HasFlag(modifier))
                {
                    return false;
                }

                modifiers |= modifier;
                continue;
            }

            if (key is not null || !VirtualKeys.TryParseName(token, out var vk))
            {
                return false;
            }

            key = vk;
        }

        if (key is null)
        {
            return false;
        }

        chord = new KeyChord(modifiers, key.Value);
        return true;
    }

    /// <summary>Parses a chord or throws <see cref="FormatException"/>.</summary>
    public static KeyChord Parse(string text) =>
        TryParse(text, out var chord)
            ? chord
            : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"Invalid hotkey '{text}'."));

    private static HotkeyModifiers ParseModifier(string token) => token.ToUpperInvariant() switch
    {
        "CTRL" or "CONTROL" => HotkeyModifiers.Control,
        "ALT" => HotkeyModifiers.Alt,
        "SHIFT" => HotkeyModifiers.Shift,
        "WIN" or "WINDOWS" => HotkeyModifiers.Win,
        _ => HotkeyModifiers.None,
    };
}

/// <summary>
/// Serializes <see cref="KeyChord"/> as its text form. Unparseable values read as <see cref="KeyChord.None"/>
/// so one bad hotkey never invalidates the whole settings file.
/// </summary>
public sealed class KeyChordJsonConverter : JsonConverter<KeyChord>
{
    /// <inheritdoc />
    public override KeyChord Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && KeyChord.TryParse(reader.GetString(), out var chord)
            ? chord
            : KeyChord.None;

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, KeyChord value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

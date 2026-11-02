using System.Globalization;

namespace Overpane.Core.Hotkeys;

/// <summary>Win32 virtual-key codes and their display names, without depending on Windows APIs.</summary>
public static class VirtualKeys
{
    /// <summary>VK_F1.</summary>
    public const int F1 = 0x70;

    /// <summary>VK_F24.</summary>
    public const int F24 = 0x87;

    private static readonly Dictionary<int, string> NamesByKey = BuildNames();

    private static readonly Dictionary<string, int> KeysByName = BuildLookup();

    /// <summary>True for Shift/Ctrl/Alt/Win virtual keys (generic and left/right variants).</summary>
    public static bool IsModifierKey(int virtualKey) => virtualKey is
        0x10 or 0x11 or 0x12 or // VK_SHIFT, VK_CONTROL, VK_MENU
        0x5B or 0x5C or // VK_LWIN, VK_RWIN
        >= 0xA0 and <= 0xA5; // VK_LSHIFT..VK_RMENU

    /// <summary>True for F1–F24.</summary>
    public static bool IsFunctionKey(int virtualKey) => virtualKey is >= F1 and <= F24;

    /// <summary>Display name of a virtual key, e.g. <c>"Z"</c>, <c>"F5"</c>, <c>"PageUp"</c>, or <c>"0x7F"</c> if unnamed.</summary>
    public static string GetName(int virtualKey) =>
        NamesByKey.TryGetValue(virtualKey, out var name)
            ? name
            : string.Create(CultureInfo.InvariantCulture, $"0x{virtualKey:X2}");

    /// <summary>Parses a key name (case-insensitive) or a <c>0xNN</c> hex code.</summary>
    public static bool TryParseName(string name, out int virtualKey)
    {
        if (KeysByName.TryGetValue(name, out virtualKey))
        {
            return true;
        }

        if (name.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(name.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out virtualKey) &&
            virtualKey is > 0 and < 0xFF)
        {
            return true;
        }

        virtualKey = 0;
        return false;
    }

    private static Dictionary<int, string> BuildNames()
    {
        var names = new Dictionary<int, string>
        {
            [0x08] = "Backspace",
            [0x09] = "Tab",
            [0x0D] = "Enter",
            [0x13] = "Pause",
            [0x1B] = "Esc",
            [0x20] = "Space",
            [0x21] = "PageUp",
            [0x22] = "PageDown",
            [0x23] = "End",
            [0x24] = "Home",
            [0x25] = "Left",
            [0x26] = "Up",
            [0x27] = "Right",
            [0x28] = "Down",
            [0x2C] = "PrintScreen",
            [0x2D] = "Insert",
            [0x2E] = "Delete",
            [0x6A] = "Multiply",
            [0x6B] = "Add",
            [0x6D] = "Subtract",
            [0x6E] = "Decimal",
            [0x6F] = "Divide",
            [0xBA] = ";",
            [0xBB] = "=",
            [0xBC] = ",",
            [0xBD] = "-",
            [0xBE] = ".",
            [0xBF] = "/",
            [0xC0] = "`",
            [0xDB] = "[",
            [0xDC] = "\\",
            [0xDD] = "]",
            [0xDE] = "'",
        };

        for (var c = '0'; c <= '9'; c++)
        {
            names[c] = new string(c, 1);
        }

        for (var c = 'A'; c <= 'Z'; c++)
        {
            names[c] = new string(c, 1);
        }

        for (var i = 0; i <= 9; i++)
        {
            names[0x60 + i] = string.Create(CultureInfo.InvariantCulture, $"Num{i}");
        }

        for (var i = 1; i <= 24; i++)
        {
            names[F1 + i - 1] = string.Create(CultureInfo.InvariantCulture, $"F{i}");
        }

        return names;
    }

    private static Dictionary<string, int> BuildLookup()
    {
        var lookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, name) in NamesByKey)
        {
            lookup[name] = key;
        }

        // Common aliases accepted on input.
        lookup["Escape"] = 0x1B;
        lookup["Return"] = 0x0D;
        lookup["Del"] = 0x2E;
        lookup["Ins"] = 0x2D;
        lookup["PgUp"] = 0x21;
        lookup["PgDn"] = 0x22;
        return lookup;
    }
}

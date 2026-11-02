namespace Overpane.Core.Settings;

/// <summary>Validation helpers for colors stored as text in settings.</summary>
public static class ColorText
{
    /// <summary>True for <c>#RRGGBB</c> hex colors.</summary>
    public static bool IsHexRgb(string? text)
    {
        if (text is not { Length: 7 } || text[0] != '#')
        {
            return false;
        }

        foreach (var c in text.AsSpan(1))
        {
            if (!char.IsAsciiHexDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}

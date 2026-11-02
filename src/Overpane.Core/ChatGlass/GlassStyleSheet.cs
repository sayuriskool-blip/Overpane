using System.Text;

namespace Overpane.Core.ChatGlass;

/// <summary>Inputs to <see cref="GlassStyleSheet.Build"/>.</summary>
/// <param name="TextHalo">Draw a contrasting halo around text so it reads over any background (CGG-006).</param>
/// <param name="UserCss">Contents of the user's override stylesheet, appended last; null or blank for none (CGG-012).</param>
public sealed record GlassStyleOptions(bool TextHalo, string? UserCss = null);

/// <summary>
/// Builds the stylesheet that turns the ChatGPT page into glass (CGG-002): every surface becomes transparent, so only
/// text, icons and images remain, while the composer and any menu, popover or dialog keep their own surface and stay
/// usable.
/// </summary>
/// <remarks>
/// The selectors are semantic (element types, ARIA roles, the composer's text field) and never use ChatGPT's class
/// names or ids: the signed-in and signed-out front ends differ, and their atomic class names change with every
/// deployment (KNOWLEDGE.md, "ChatGPT web app").
/// </remarks>
public static class GlassStyleSheet
{
    /// <summary>
    /// Elements that keep their own surface: the composer (the form around the prompt's text field) and every menu,
    /// popover, dialog, list box and tooltip.
    /// </summary>
    public const string KeptSurfaces =
        "dialog, [role=dialog], [role=alertdialog], [role=menu], [role=listbox], [role=tooltip], [popover], " +
        "[data-radix-popper-content-wrapper], form:has(textarea, [contenteditable=true])";

    /// <summary>Matches every element outside the kept surfaces.</summary>
    public const string GlassElements = ":not(:is(" + KeptSurfaces + "), :is(" + KeptSurfaces + ") *)";

    // Black for light text, white for dark text. Relative color syntax derives it from each element's own text color,
    // so the halo works in both page themes and on colored text: the luminance test is scaled far past 0..255 and
    // clamped by rgb(). Verified in WebView2 156 (KNOWLEDGE.md).
    private const string HaloChannel =
        "calc((0.55 - (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255) * 100000)";

    private static readonly string HaloColorTight = $"rgb(from currentColor {HaloChannel} {HaloChannel} {HaloChannel} / 1)";
    private static readonly string HaloColorWide = $"rgb(from currentColor {HaloChannel} {HaloChannel} {HaloChannel} / 0.75)";

    /// <summary>Returns the complete stylesheet for <paramref name="options"/>.</summary>
    public static string Build(GlassStyleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var css = new StringBuilder();
        css.AppendLine("/* Overpane ChatGPT Glass (CGG-002): clear every surface except the composer, menus and dialogs. */");
        css.Append(GlassElements).AppendLine(",");
        css.Append(GlassElements).AppendLine("::before,");
        css.Append(GlassElements).AppendLine("::after {");
        css.AppendLine("  background-color: transparent !important;");
        css.AppendLine("  background-image: none !important;");
        css.AppendLine("  box-shadow: none !important;");
        css.AppendLine("  backdrop-filter: none !important;");
        css.AppendLine("}");

        if (options.TextHalo)
        {
            css.AppendLine("/* CGG-006: halo in the opposite brightness of each element's text color. */");
            css.Append(GlassElements).AppendLine(" {");
            // Fallback for engines without relative colors; the next declaration replaces it where supported.
            css.AppendLine("  text-shadow: 0 0 1px rgb(0 0 0 / 1), 0 0 4px rgb(0 0 0 / 0.75) !important;");
            css.Append("  text-shadow: 0 0 1px ").Append(HaloColorTight)
                .Append(", 0 0 4px ").Append(HaloColorWide).AppendLine(" !important;");
            css.AppendLine("}");
        }

        if (!string.IsNullOrWhiteSpace(options.UserCss))
        {
            css.AppendLine("/* glass.user.css (CGG-012) */");
            css.AppendLine(options.UserCss);
        }

        return css.ToString();
    }
}

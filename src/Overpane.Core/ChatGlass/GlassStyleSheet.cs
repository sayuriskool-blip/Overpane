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

    /// <summary>
    /// The user's chosen look while glass is on (CGG-019…CGG-022). Selectors use ARIA labels and data attributes
    /// observed on the signed-in site in November 2026 (KNOWLEDGE.md); hiding is purely visual, so keyboard use
    /// (Enter sends) and drag-and-drop or paste attachments keep working.
    /// </summary>
    internal const string RRStudioLook =
        """
        /* CGG-019: one typewriter font for all page text, code included (math keeps its own fonts). */
        body, body *:not(svg, svg *, .katex, .katex *) {
          font-family: "Lucida Console", "Lucida Sans Typewriter", monospace !important;
        }

        /* CGG-020: controls the user removed: header actions, message action bars except copy, the code-block
           wrap toggle, the composer's attach, dictation, voice and send buttons, the disclaimer, and web citations. */
        button:is([aria-label="New chat"], [aria-label="Chat actions"], [aria-label="Share"]),
        main button:is([aria-label="Copy message"], [aria-label="Share prompt"], [aria-label="Edit message"],
          [aria-label="Read aloud"], [aria-label="Regenerate response"], [aria-label="More actions"],
          [aria-label="Enable word wrap"], [aria-label="Disable word wrap"]),
        form:has([contenteditable=true], textarea) button:is([aria-label="Add files and more"], [aria-label="Dictate"],
          [aria-label="Start Voice"], [aria-label*="Send"], [data-testid="send-button"]),
        #composer-submit-button,
        [data-overpane-disclaimer],
        nav[aria-label="Breadcrumb"],
        :is(button, [role=button], a):has([data-d-component="favicon"]),
        [data-d-component="favicon"] {
          display: none !important;
        }
        [data-code-block] { border-color: transparent !important; }

        /* CGG-021: the composer has no surface, border, outline or shadow, no placeholder, and no color. */
        form:has([contenteditable=true], textarea),
        form:has([contenteditable=true], textarea) * {
          background: transparent !important;
          box-shadow: none !important;
          border-color: transparent !important;
          outline: none !important;
        }
        form:has([contenteditable=true], textarea) :is(button, svg, img) { filter: grayscale(1) !important; }
        [contenteditable=true] [data-placeholder]::before,
        form textarea::placeholder { color: transparent !important; }

        /* CGG-024: copy buttons of a reply and of its code blocks appear only while that reply is hovered. */
        [data-turn-key] button:is([aria-label="Copy"], [aria-label="Copy code"]) {
          opacity: 0 !important;
          transition: opacity 0.15s ease !important;
        }
        [data-turn-key]:hover button:is([aria-label="Copy"], [aria-label="Copy code"]),
        [data-turn-key] button:is([aria-label="Copy"], [aria-label="Copy code"]):focus-visible { opacity: 1 !important; }

        /* CGG-026: nothing in a reply is bold (bold text, headings, table headers). */
        [data-turn-key] * { font-weight: normal !important; }

        /* CGG-028: images the user uploaded (in sent messages and waiting in the composer) are square-cornered,
           grayscale and partly transparent. */
        [aria-label="User attachment"], [aria-label="User attachment"] *,
        form:has([contenteditable=true], textarea) :is(img, img *, :has(> img)) { border-radius: 0 !important; }
        [aria-label="User attachment"] img,
        form:has([contenteditable=true], textarea) img {
          filter: grayscale(1) !important;
          opacity: 0.7 !important;
        }

        /* CGG-025: no scrollbars or scroll arrows; the wheel, keyboard and touch still scroll. */
        * { scrollbar-width: none !important; }
        ::-webkit-scrollbar { display: none !important; }

        /* CGG-022: a "_" prompt marker where typing starts, on the first line's baseline. */
        [data-rich-text-layout]:has(> [contenteditable=true][role=textbox]) {
          display: flex !important;
          align-items: first baseline !important;
        }
        [data-rich-text-layout]:has(> [contenteditable=true][role=textbox])::before {
          content: "_";
          flex: none;
          margin-inline-end: 1ch;
          color: CanvasText;
          opacity: 0.75;
          pointer-events: none;
        }
        [data-rich-text-layout] > [contenteditable=true][role=textbox] {
          flex: 1 1 auto !important;
          min-width: 0 !important;
        }

        /* CGG-022: in the one-line composer, the effort/model button sits left of the marker. Only grid placement
           changes; the DOM is untouched. The multi-line composer keeps the site's own layout. */
        [data-composer-footer-responsive][data-composer-layout=single-line] {
          grid-template-columns: max-content minmax(0, 1fr) !important;
          grid-template-areas: none !important;
        }
        [data-composer-footer-responsive][data-composer-layout=single-line] > :is([data-composer-trailing-controls],
          [data-composer-leading-controls], [data-composer-expansion-control]) { grid-column: 1 !important; grid-row: 1 !important; }
        [data-composer-footer-responsive][data-composer-layout=single-line] > [data-composer-layout] {
          grid-column: 2 !important;
          grid-row: 1 !important;
        }

        """;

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

        css.Append(RRStudioLook);

        if (!string.IsNullOrWhiteSpace(options.UserCss))
        {
            css.AppendLine("/* glass.user.css (CGG-012) */");
            css.AppendLine(options.UserCss);
        }

        return css.ToString();
    }
}

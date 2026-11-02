using System.Text.Json;

namespace Overpane.Core.ChatGlass;

/// <summary>What the page should show: whether glass is on, and the stylesheet to use while it is.</summary>
/// <param name="Enabled">Glass on (CGG-002) or off (CGG-003).</param>
/// <param name="Css">Stylesheet from <see cref="GlassStyleSheet.Build"/>.</param>
public sealed record GlassPageState(bool Enabled, string Css);

/// <summary>
/// JavaScript that applies <see cref="GlassPageState"/> inside the ChatGPT page. The stylesheet is a constructed
/// <c>CSSStyleSheet</c> in <c>document.adoptedStyleSheets</c>, so the page's DOM is never touched and its framework
/// cannot remove or trip over it (CGG-002, CGG-003).
/// </summary>
public static class GlassPageScript
{
    /// <summary>Name of the page-global object the scripts share.</summary>
    public const string GlobalName = "__overpaneGlass";

    /// <summary>
    /// Script registered to run when each document (and frame) is created, before the page's own scripts. It installs
    /// the bridge object and applies <paramref name="state"/>. It also re-adds the sheet every second, in case the page
    /// replaces <c>document.adoptedStyleSheets</c>.
    /// </summary>
    public static string Install(GlassPageState state) =>
        """
        (() => {
          'use strict';
          const initial = __STATE__;
          const existing = globalThis.__NAME__;
          if (existing) { existing.set(initial); return; }
          let sheet = null;
          let enabled = false;
          const sync = () => {
            if (!sheet) return;
            const sheets = document.adoptedStyleSheets;
            const present = sheets.includes(sheet);
            if (enabled && !present) document.adoptedStyleSheets = [...sheets, sheet];
            else if (!enabled && present) document.adoptedStyleSheets = sheets.filter(s => s !== sheet);
          };
          const api = Object.freeze({
            set(state) {
              try {
                sheet ??= new CSSStyleSheet();
                sheet.replaceSync(String(state.css));
                enabled = state.enabled === true;
                sync();
              } catch (e) {
                console.warn('Overpane glass: could not apply the stylesheet', e);
              }
            },
          });
          Object.defineProperty(globalThis, '__NAME__', { value: api });
          api.set(initial);
          setInterval(sync, 1000);
        })();
        """
            .Replace("__NAME__", GlobalName, StringComparison.Ordinal)
            .Replace("__STATE__", ToJson(state), StringComparison.Ordinal);

    /// <summary>Script that applies <paramref name="state"/> to an already loaded document.</summary>
    public static string Apply(GlassPageState state) => $"globalThis.{GlobalName}?.set({ToJson(state)});";

    /// <summary>
    /// The state as a JSON object literal. The default encoder escapes quotes, line breaks, <c>&lt;</c>, <c>&gt;</c>,
    /// <c>&amp;</c> and non-ASCII, so any user stylesheet text embeds safely in a script.
    /// </summary>
    internal static string ToJson(GlassPageState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var enabled = state.Enabled ? "true" : "false";
        return $"{{\"enabled\":{enabled},\"css\":{JsonSerializer.Serialize(state.Css)}}}";
    }
}

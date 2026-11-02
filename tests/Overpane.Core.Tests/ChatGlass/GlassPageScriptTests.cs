using System.Text.Json;
using Overpane.Core.ChatGlass;

namespace Overpane.Core.Tests.ChatGlass;

public sealed class GlassPageScriptTests
{
    [Fact]
    public void State_serializes_as_a_json_object_CGG_002()
    {
        using var json = JsonDocument.Parse(GlassPageScript.ToJson(new GlassPageState(true, "a { color: red; }")));

        Assert.True(json.RootElement.GetProperty("enabled").GetBoolean());
        Assert.Equal("a { color: red; }", json.RootElement.GetProperty("css").GetString());
    }

    [Fact]
    public void Hostile_css_text_cannot_break_out_of_the_script_CGG_012()
    {
        var lineSeparator = char.ConvertFromUtf32(0x2028);
        var css = "\"}); alert('x'); ({\"\n</script><script>alert(1)</script>" + lineSeparator + "`${x}`";

        var json = GlassPageScript.ToJson(new GlassPageState(false, css));

        using var parsed = JsonDocument.Parse(json);
        Assert.Equal(css, parsed.RootElement.GetProperty("css").GetString());
        Assert.False(parsed.RootElement.GetProperty("enabled").GetBoolean());
        Assert.DoesNotContain("</script>", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\n", json, StringComparison.Ordinal);
        Assert.DoesNotContain(lineSeparator, json, StringComparison.Ordinal);
        Assert.DoesNotContain("'", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_script_embeds_the_state_and_uses_adopted_style_sheets()
    {
        var state = new GlassPageState(true, "p { color: white; }");

        var script = GlassPageScript.Install(state);

        Assert.Contains(GlassPageScript.ToJson(state), script, StringComparison.Ordinal);
        Assert.Contains("adoptedStyleSheets", script, StringComparison.Ordinal);
        Assert.Contains(GlassPageScript.GlobalName, script, StringComparison.Ordinal);
        Assert.DoesNotContain("__NAME__", script, StringComparison.Ordinal);
        Assert.DoesNotContain("__STATE__", script, StringComparison.Ordinal);
        Assert.DoesNotContain("appendChild", script, StringComparison.Ordinal); // never touches the page's DOM
    }

    [Fact]
    public void Apply_script_is_a_safe_no_op_without_the_bridge()
    {
        var script = GlassPageScript.Apply(new GlassPageState(false, string.Empty));

        Assert.Equal($"globalThis.{GlassPageScript.GlobalName}?.set({{\"enabled\":false,\"css\":\"\"}});", script);
    }
}

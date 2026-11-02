using System.Text.Json;
using Overpane.Core.ChatGlass;
using Overpane.Core.Hotkeys;

namespace Overpane.Core.Tests.ChatGlass;

public sealed class ChatGlassBrandingTests
{
    [Fact]
    public void Names_match_CGG_017_018()
    {
        Assert.Equal("RRStudio", ChatGlassBranding.ProductName);
        Assert.Equal("ChatGPT", ChatGlassBranding.InterfaceWord);
        Assert.Equal("----", ChatGlassBranding.InterfaceReplacement);
    }

    [Fact]
    public void Hotkey_descriptions_use_the_product_name_CGG_018()
    {
        foreach (var action in HotkeyCatalog.Available)
        {
            var info = HotkeyCatalog.Get(action);
            Assert.DoesNotContain("ChatGPT", info.Name + info.Description, StringComparison.Ordinal);
        }

        Assert.Contains("RRStudio", HotkeyCatalog.Get(HotkeyAction.ToggleChatGlassWindow).Name, StringComparison.Ordinal);
    }

    [Fact]
    public void Rename_script_embeds_both_words_as_json_strings_CGG_017()
    {
        var script = ChatGlassBranding.InterfaceRenameScript();

        Assert.Contains("const word = " + JsonSerializer.Serialize("ChatGPT") + ";", script, StringComparison.Ordinal);
        Assert.Contains("const replacement = " + JsonSerializer.Serialize("----") + ";", script, StringComparison.Ordinal);
        Assert.DoesNotContain("__WORD__", script, StringComparison.Ordinal);
        Assert.DoesNotContain("__REPLACEMENT__", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Rename_script_leaves_conversations_and_the_composer_alone_CGG_017()
    {
        var script = ChatGlassBranding.InterfaceRenameScript();

        Assert.Contains("[data-message-author-role]", script, StringComparison.Ordinal);
        Assert.Contains("[contenteditable]", script, StringComparison.Ordinal);
        Assert.Contains("textarea", script, StringComparison.Ordinal);
        Assert.Contains("window !== window.top", script, StringComparison.Ordinal);
        Assert.Contains("isSite('chatgpt.com')", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Composer_placeholder_is_redrawn_by_a_stylesheet_not_by_editing_the_editor_CGG_017()
    {
        var script = ChatGlassBranding.InterfaceRenameScript();

        Assert.Contains("data-placeholder", script, StringComparison.Ordinal);
        Assert.Contains("adoptedStyleSheets", script, StringComparison.Ordinal);
        Assert.DoesNotContain("setAttribute('data-placeholder'", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Svg_wordmarks_give_way_to_their_hidden_text_CGG_017()
    {
        var script = ChatGlassBranding.InterfaceRenameScript();

        Assert.Contains("svg[role=\"img\"] { display: none !important; }", script, StringComparison.Ordinal);
        Assert.Contains("getAttribute('role') === 'img'", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Hostile_words_cannot_break_out_of_the_script()
    {
        var script = ChatGlassBranding.InterfaceRenameScript("a'\"</script>\n", "b'\"");

        Assert.DoesNotContain("</script>", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(JsonSerializer.Serialize("a'\"</script>\n"), script, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_word_is_rejected() =>
        Assert.Throws<ArgumentException>(() => ChatGlassBranding.InterfaceRenameScript(string.Empty, "x"));
}

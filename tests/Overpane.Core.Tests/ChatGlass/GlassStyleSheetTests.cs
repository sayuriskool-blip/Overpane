using Overpane.Core.ChatGlass;

namespace Overpane.Core.Tests.ChatGlass;

public sealed class GlassStyleSheetTests
{
    [Fact]
    public void Surfaces_and_their_pseudo_elements_become_transparent_CGG_002()
    {
        var css = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: false));

        Assert.Contains("background-color: transparent !important;", css, StringComparison.Ordinal);
        Assert.Contains("background-image: none !important;", css, StringComparison.Ordinal);
        Assert.Contains(GlassStyleSheet.GlassElements + "::before", css, StringComparison.Ordinal);
        Assert.Contains(GlassStyleSheet.GlassElements + "::after", css, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("form:has(textarea, [contenteditable=true])")] // the composer
    [InlineData("[role=menu]")]
    [InlineData("[role=dialog]")]
    [InlineData("dialog")]
    [InlineData("[popover]")]
    [InlineData("[role=listbox]")]
    [InlineData("[role=tooltip]")]
    public void Composer_menus_and_dialogs_keep_their_surface_CGG_002(string kept) =>
        Assert.Contains(kept, GlassStyleSheet.KeptSurfaces, StringComparison.Ordinal);

    [Fact]
    public void Kept_surfaces_and_everything_inside_them_are_excluded_CGG_002() =>
        Assert.Equal(
            ":not(:is(" + GlassStyleSheet.KeptSurfaces + "), :is(" + GlassStyleSheet.KeptSurfaces + ") *)",
            GlassStyleSheet.GlassElements);

    [Fact]
    public void Selectors_never_use_ChatGpts_class_names_or_ids()
    {
        // ChatGPT's class names change with every deployment and differ between its signed-in and signed-out front ends.
        Assert.DoesNotContain('.', GlassStyleSheet.GlassElements);
        Assert.DoesNotContain('#', GlassStyleSheet.GlassElements);
    }

    [Fact]
    public void Text_halo_is_adaptive_and_optional_CGG_006()
    {
        var withHalo = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true));
        var withoutHalo = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: false));

        Assert.Contains("text-shadow", withHalo, StringComparison.Ordinal);
        Assert.Contains("rgb(from currentColor", withHalo, StringComparison.Ordinal);
        Assert.DoesNotContain("text-shadow", withoutHalo, StringComparison.Ordinal);
    }

    [Fact]
    public void Halo_fallback_comes_before_the_relative_color_declaration_CGG_006()
    {
        // Engines without relative colors drop the second declaration and keep the plain black halo.
        var css = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true));

        var fallback = css.IndexOf("text-shadow: 0 0 1px rgb(0 0 0", StringComparison.Ordinal);
        var adaptive = css.IndexOf("text-shadow: 0 0 1px rgb(from currentColor", StringComparison.Ordinal);
        Assert.True(fallback >= 0 && adaptive > fallback);
    }

    [Fact]
    public void User_css_is_appended_last_CGG_012()
    {
        const string user = "nav { visibility: hidden !important; }";

        var css = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true, UserCss: user));

        Assert.EndsWith(user + Environment.NewLine, css, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n ")]
    public void Blank_user_css_adds_nothing_CGG_012(string? user) =>
        Assert.Equal(
            GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true)),
            GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true, UserCss: user)));

    [Fact]
    public void Braces_and_parentheses_are_balanced()
    {
        var css = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true));

        Assert.Equal(css.Count(c => c == '{'), css.Count(c => c == '}'));
        Assert.Equal(css.Count(c => c == '('), css.Count(c => c == ')'));
    }

    [Fact]
    public void Glass_uses_lucida_console_everywhere_including_code_CGG_019()
    {
        var css = GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: false));

        Assert.Contains("font-family: \"Lucida Console\"", css, StringComparison.Ordinal);
        Assert.Contains("body, body *:not(svg, svg *, .katex, .katex *)", css, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[aria-label=\"New chat\"]")]
    [InlineData("[aria-label=\"Share\"]")]
    [InlineData("[aria-label=\"Regenerate response\"]")]
    [InlineData("[aria-label=\"Edit message\"]")]
    [InlineData("[aria-label=\"Add files and more\"]")]
    [InlineData("[aria-label=\"Start Voice\"]")]
    [InlineData("[aria-label*=\"Send\"]")]
    [InlineData("[data-overpane-disclaimer]")]
    [InlineData("[data-d-component=\"favicon\"]")]
    [InlineData("nav[aria-label=\"Breadcrumb\"]")]
    [InlineData("::-webkit-scrollbar { display: none !important; }")]
    public void Removed_controls_are_hidden_CGG_020(string selector) =>
        Assert.Contains(selector, GlassStyleSheet.RRStudioLook, StringComparison.Ordinal);

    [Fact]
    public void Kept_controls_are_not_hidden_CGG_020()
    {
        // The user kept the copy buttons (shown on hover), the model picker and the sidebar toggle.
        var hiddenBlock = GlassStyleSheet.RRStudioLook[..GlassStyleSheet.RRStudioLook.IndexOf("display: none", StringComparison.Ordinal)];
        Assert.DoesNotContain("\"Copy\"", hiddenBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Copy code", hiddenBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("reasoning", hiddenBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("Select", hiddenBlock, StringComparison.Ordinal);
        Assert.DoesNotContain("sidebar", hiddenBlock, StringComparison.Ordinal);
    }

    [Fact]
    public void Composer_is_bare_with_a_prompt_marker_and_no_placeholder_CGG_021_022()
    {
        var look = GlassStyleSheet.RRStudioLook;

        Assert.Contains("content: \"_\";", look, StringComparison.Ordinal);
        Assert.Contains("[data-composer-trailing-controls]", look, StringComparison.Ordinal);
        Assert.Contains("[data-placeholder]::before", look, StringComparison.Ordinal);
        Assert.Contains("filter: grayscale(1)", look, StringComparison.Ordinal);
        Assert.Contains("box-shadow: none !important;", look, StringComparison.Ordinal);
    }

    [Fact]
    public void Look_applies_only_while_glass_is_on()
    {
        // The look is part of the glass stylesheet, which the page script removes when glass is off.
        Assert.Contains(GlassStyleSheet.RRStudioLook, GlassStyleSheet.Build(new GlassStyleOptions(TextHalo: true)), StringComparison.Ordinal);
    }

    [Fact]
    public void Copy_buttons_show_only_while_the_reply_is_hovered_CGG_024()
    {
        var look = GlassStyleSheet.RRStudioLook;

        Assert.Contains("[data-turn-key] button:is([aria-label=\"Copy\"], [aria-label=\"Copy code\"]) {", look, StringComparison.Ordinal);
        Assert.Contains("opacity: 0 !important;", look, StringComparison.Ordinal);
        Assert.Contains("[data-turn-key]:hover button:is([aria-label=\"Copy\"], [aria-label=\"Copy code\"])", look, StringComparison.Ordinal);
    }

    [Fact]
    public void Replies_have_no_bold_text_CGG_026() =>
        Assert.Contains("[data-turn-key] * { font-weight: normal !important; }", GlassStyleSheet.RRStudioLook, StringComparison.Ordinal);

    [Fact]
    public void Uploaded_images_are_square_gray_and_translucent_CGG_028()
    {
        var look = GlassStyleSheet.RRStudioLook;

        Assert.Contains("[aria-label=\"User attachment\"], [aria-label=\"User attachment\"] *,", look, StringComparison.Ordinal);
        Assert.Contains("border-radius: 0 !important;", look, StringComparison.Ordinal);
        Assert.Contains("opacity: 0.7 !important;", look, StringComparison.Ordinal);
    }
}

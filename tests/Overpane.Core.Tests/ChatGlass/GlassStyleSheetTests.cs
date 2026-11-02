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
}

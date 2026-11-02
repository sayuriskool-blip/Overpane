using Overpane.Core.ChatGlass;

namespace Overpane.Core.Tests.ChatGlass;

public sealed class ChatGlassNavigationTests
{
    private static readonly Uri ChatPage = new("https://chatgpt.com/c/123");

    [Theory]
    [InlineData("https://chatgpt.com/")]
    [InlineData("https://chatgpt.com/c/abc")]
    [InlineData("https://auth.openai.com/log-in")]
    [InlineData("https://help.openai.com/en/articles/1")]
    [InlineData("HTTPS://CHATGPT.COM/")]
    public void ChatGpt_addresses_are_recognized_CGG_011(string address) =>
        Assert.True(ChatGlassNavigation.IsChatGpt(new Uri(address)));

    [Theory]
    [InlineData("https://notchatgpt.com/")]
    [InlineData("https://chatgpt.com.evil.example/")]
    [InlineData("https://example.com/?chatgpt.com")]
    [InlineData("ftp://chatgpt.com/")]
    public void Lookalike_addresses_are_not_ChatGpt_CGG_011(string address) =>
        Assert.False(ChatGlassNavigation.IsChatGpt(new Uri(address)));

    [Fact]
    public void Home_is_ChatGpt_over_https()
    {
        Assert.Equal(Uri.UriSchemeHttps, ChatGlassNavigation.Home.Scheme);
        Assert.True(ChatGlassNavigation.IsChatGpt(ChatGlassNavigation.Home));
    }

    [Fact]
    public void Clicking_a_link_from_ChatGpt_to_another_site_opens_the_default_browser_CGG_011()
    {
        var target = ChatGlassNavigation.ForNavigation(new Uri("https://en.wikipedia.org/wiki/Glass"), ChatPage, userInitiated: true, redirected: false);

        Assert.Equal(NavigationTarget.DefaultBrowser, target);
    }

    [Fact]
    public void Navigating_within_ChatGpt_stays_in_the_window_CGG_011()
    {
        var target = ChatGlassNavigation.ForNavigation(new Uri("https://chatgpt.com/c/456"), ChatPage, userInitiated: true, redirected: false);

        Assert.Equal(NavigationTarget.InApp, target);
    }

    [Fact]
    public void Sign_in_redirects_to_any_identity_provider_stay_in_the_window_CGG_013()
    {
        var authPage = new Uri("https://auth.openai.com/authorize");

        Assert.Equal(NavigationTarget.InApp,
            ChatGlassNavigation.ForNavigation(new Uri("https://accounts.google.com/o/oauth2/auth"), authPage, userInitiated: false, redirected: true));
        Assert.Equal(NavigationTarget.InApp,
            ChatGlassNavigation.ForNavigation(new Uri("https://sso.example-company.com/login"), authPage, userInitiated: true, redirected: true));
    }

    [Fact]
    public void Clicks_on_a_sign_in_page_stay_in_the_window_CGG_013()
    {
        // e.g. "Use another account" on Google's page, or a company SSO page's own links.
        var googlePage = new Uri("https://accounts.google.com/signin");

        var target = ChatGlassNavigation.ForNavigation(new Uri("https://accounts.google.com/AccountChooser"), googlePage, userInitiated: true, redirected: false);

        Assert.Equal(NavigationTarget.InApp, target);
    }

    [Fact]
    public void Script_driven_navigation_from_ChatGpt_stays_in_the_window()
    {
        var target = ChatGlassNavigation.ForNavigation(new Uri("https://login.microsoftonline.com/common"), ChatPage, userInitiated: false, redirected: false);

        Assert.Equal(NavigationTarget.InApp, target);
    }

    [Fact]
    public void First_navigation_stays_in_the_window()
    {
        var target = ChatGlassNavigation.ForNavigation(ChatGlassNavigation.Home, current: null, userInitiated: false, redirected: false);

        Assert.Equal(NavigationTarget.InApp, target);
    }

    [Theory]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("ms-settings:privacy")]
    [InlineData("vscode://file/C:/x")]
    [InlineData("javascript:alert(1)")]
    public void Non_web_schemes_are_blocked_CGG_011(string address)
    {
        var uri = new Uri(address);

        Assert.Equal(NavigationTarget.Blocked, ChatGlassNavigation.ForNavigation(uri, ChatPage, userInitiated: true, redirected: false));
        Assert.Equal(NavigationTarget.Blocked, ChatGlassNavigation.ForNewWindow(uri));
    }

    [Fact]
    public void Mail_links_go_to_the_default_mail_handler()
    {
        var mail = new Uri("mailto:someone@example.com");

        Assert.Equal(NavigationTarget.DefaultBrowser, ChatGlassNavigation.ForNavigation(mail, ChatPage, userInitiated: true, redirected: false));
        Assert.Equal(NavigationTarget.DefaultBrowser, ChatGlassNavigation.ForNewWindow(mail));
    }

    [Fact]
    public void About_blank_stays_in_the_window() =>
        Assert.Equal(NavigationTarget.InApp, ChatGlassNavigation.ForNavigation(new Uri("about:blank"), ChatPage, userInitiated: false, redirected: false));

    [Fact]
    public void Relative_addresses_are_blocked()
    {
        var relative = new Uri("/c/123", UriKind.Relative);

        Assert.Equal(NavigationTarget.Blocked, ChatGlassNavigation.ForNewWindow(relative));
        Assert.Equal(NavigationTarget.Blocked, ChatGlassNavigation.ForNavigation(relative, ChatPage, userInitiated: true, redirected: false));
    }

    [Theory]
    [InlineData("https://www.example.com/article")]
    [InlineData("https://chatgpt.com/c/another")]
    [InlineData("https://help.openai.com/en/")]
    public void New_windows_open_in_the_default_browser_CGG_011(string address) =>
        Assert.Equal(NavigationTarget.DefaultBrowser, ChatGlassNavigation.ForNewWindow(new Uri(address)));

    [Theory]
    [InlineData("https://auth.openai.com/popup")]
    [InlineData("https://accounts.google.com/o/oauth2/v2/auth")]
    [InlineData("https://login.microsoftonline.com/common/oauth2")]
    [InlineData("https://login.live.com/oauth20_authorize.srf")]
    [InlineData("https://appleid.apple.com/auth/authorize")]
    public void Sign_in_popups_open_in_the_app_CGG_013(string address) =>
        Assert.Equal(NavigationTarget.InApp, ChatGlassNavigation.ForNewWindow(new Uri(address)));
}

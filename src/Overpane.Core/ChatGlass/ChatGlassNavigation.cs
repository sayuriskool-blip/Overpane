namespace Overpane.Core.ChatGlass;

/// <summary>Where a link or navigation from the ChatGPT page should go (CGG-011).</summary>
public enum NavigationTarget
{
    /// <summary>Load inside the glass window (or, for a new window, let the browser control open its own popup).</summary>
    InApp,

    /// <summary>Cancel it and open the address in the user's default browser.</summary>
    DefaultBrowser,

    /// <summary>Cancel it without opening anything.</summary>
    Blocked,
}

/// <summary>
/// Decides which navigations stay in the ChatGPT Glass window (CGG-011, CGG-013). ChatGPT and its sign-in flow stay in
/// the window; links the user follows from ChatGPT to other sites open in the default browser; only web and mail
/// addresses ever reach the shell.
/// </summary>
public static class ChatGlassNavigation
{
    /// <summary>The page the window opens and the "ChatGPT home" command returns to.</summary>
    public static Uri Home { get; } = new("https://chatgpt.com/");

    // ChatGPT's own sites, including subdomains (auth.openai.com runs the sign-in flow).
    private static readonly string[] ChatGptDomains = ["chatgpt.com", "openai.com"];

    // Popup windows that sign-in flows may open; everything else from window.open goes to the default browser.
    private static readonly string[] SignInPopupHosts =
    [
        "auth.openai.com", "accounts.google.com", "login.microsoftonline.com", "login.live.com", "appleid.apple.com",
    ];

    /// <summary>True when <paramref name="uri"/> belongs to ChatGPT (chatgpt.com, openai.com, or a subdomain).</summary>
    public static bool IsChatGpt(Uri? uri) =>
        uri is { IsAbsoluteUri: true } && IsWeb(uri) && ChatGptDomains.Any(domain => IsSameOrSubdomain(uri.Host, domain));

    /// <summary>
    /// A top-level navigation of the window's page to <paramref name="target"/>.
    /// </summary>
    /// <param name="target">Where the page is going.</param>
    /// <param name="current">The page currently shown; null before the first navigation.</param>
    /// <param name="userInitiated">The user clicked or typed something that caused it.</param>
    /// <param name="redirected">It is a server redirect of an earlier navigation.</param>
    public static NavigationTarget ForNavigation(Uri target, Uri? current, bool userInitiated, bool redirected)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!target.IsAbsoluteUri)
        {
            return NavigationTarget.Blocked;
        }

        if (target.Scheme is "about" or "blob")
        {
            return NavigationTarget.InApp;
        }

        if (target.Scheme == Uri.UriSchemeMailto)
        {
            return NavigationTarget.DefaultBrowser;
        }

        if (!IsWeb(target))
        {
            return NavigationTarget.Blocked;
        }

        // ChatGPT itself; redirects and script-driven hops of a sign-in flow, which may pass through any identity
        // provider (including a company's own); and anything while the page is not ChatGPT, i.e. mid sign-in.
        if (IsChatGpt(target) || redirected || !userInitiated || current is null || !IsChatGpt(current))
        {
            return NavigationTarget.InApp;
        }

        // The user followed a link from ChatGPT to another site.
        return NavigationTarget.DefaultBrowser;
    }

    /// <summary>A request from the page to open <paramref name="target"/> in a new window (<c>target=_blank</c>, <c>window.open</c>).</summary>
    public static NavigationTarget ForNewWindow(Uri target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!target.IsAbsoluteUri)
        {
            return NavigationTarget.Blocked;
        }

        if (IsWeb(target) && SignInPopupHosts.Any(host => string.Equals(target.Host, host, StringComparison.OrdinalIgnoreCase)))
        {
            return NavigationTarget.InApp;
        }

        return IsWeb(target) || target.Scheme == Uri.UriSchemeMailto ? NavigationTarget.DefaultBrowser : NavigationTarget.Blocked;
    }

    private static bool IsWeb(Uri uri) => uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp;

    private static bool IsSameOrSubdomain(string host, string domain) =>
        string.Equals(host, domain, StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
}

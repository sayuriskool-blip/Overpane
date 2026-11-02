using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Overpane.App.Shell.Hotkeys;
using Overpane.App.Shell.Settings.Pages;
using Overpane.Core.Settings;
using Overpane.Core.Startup;

namespace Overpane.App.Shell.Settings;

/// <summary>
/// The Settings window (SHELL-070): left navigation, one page per area. Pages are created lazily and cached; each page
/// subscribes to live changes only while it is loaded.
/// </summary>
internal sealed partial class SettingsWindow : Window
{
    private readonly Dictionary<SettingsPage, FrameworkElement> _pageCache = [];
    private readonly Func<SettingsPage, FrameworkElement> _createPage;

    public SettingsWindow(SettingsService settings, HotkeyService hotkeys, AppPaths paths)
    {
#pragma warning disable WPF0001 // Fluent ThemeMode is marked experimental in .NET 10 WPF; scoped to this window only.
        ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        InitializeComponent();

        _createPage = page => page switch
        {
            SettingsPage.General => new GeneralPage(settings),
            SettingsPage.Hotkeys => new HotkeysPage(settings, hotkeys),
            SettingsPage.About => new AboutPage(paths),
            _ => PlaceholderPage.For(page),
        };

        foreach (var page in SettingsPages.InThisBuild)
        {
            Navigation.Items.Add(CreateNavigationItem(page));
        }

        Navigation.SelectedIndex = 0;
    }

    /// <summary>Selects <paramref name="page"/> in the navigation.</summary>
    public void ShowPage(SettingsPage page) =>
        Navigation.SelectedItem = Navigation.Items.OfType<ListBoxItem>().FirstOrDefault(item => item.Tag is SettingsPage tag && tag == page);

    private static ListBoxItem CreateNavigationItem(SettingsPage page)
    {
        var (title, glyph) = SettingsPages.Describe(page);
        var content = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 2, 0) };
        var icon = new TextBlock { Text = glyph, FontSize = 16, Width = 24, VerticalAlignment = VerticalAlignment.Center };
        icon.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        content.Children.Add(icon);
        content.Children.Add(new TextBlock { Text = title, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });

        var item = new ListBoxItem { Content = content, Tag = page };
        AutomationProperties.SetName(item, title);
        return item;
    }

    private void OnNavigationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Navigation.SelectedItem is not ListBoxItem { Tag: SettingsPage page })
        {
            return;
        }

        if (!_pageCache.TryGetValue(page, out var element))
        {
            element = _createPage(page);
            _pageCache[page] = element;
        }

        PageTitle.Text = SettingsPages.Describe(page).Title;
        PageHost.Content = element;
    }
}

/// <summary>Settings sections in navigation order.</summary>
internal enum SettingsPage
{
    General,
    Toolbar,
    Hotkeys,
    AlwaysOnTop,
    PipAndCrop,
    Glass,
    Exclusions,
    About,
}

/// <summary>Titles and icons for <see cref="SettingsPage"/>.</summary>
internal static class SettingsPages
{
    /// <summary>
    /// Pages this build shows. The ChatGPT Glass build has hotkeys and About; its window settings are in the window's
    /// own menu (docs/special/chatgpt-glass.md).
    /// </summary>
    public static IReadOnlyList<SettingsPage> InThisBuild { get; } = [SettingsPage.Hotkeys, SettingsPage.About];

    public static (string Title, string Glyph) Describe(SettingsPage page) => page switch
    {
        SettingsPage.General => ("General", ""),
        SettingsPage.Toolbar => ("Toolbar", ""),
        SettingsPage.Hotkeys => ("Hotkeys", ""),
        SettingsPage.AlwaysOnTop => ("Always on Top", ""),
        SettingsPage.PipAndCrop => ("Picture in Picture & Crop", ""),
        SettingsPage.Glass => ("Glass Mode", ""),
        SettingsPage.Exclusions => ("Exclusions", ""),
        SettingsPage.About => ("About", ""),
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, null),
    };
}

using System.Windows;
using System.Windows.Controls;

namespace Overpane.App.Shell.Settings.Pages;

/// <summary>Content for sections whose feature has not shipped yet (filled in M2–M5).</summary>
internal static class PlaceholderPage
{
    public static FrameworkElement For(SettingsPage page)
    {
        var text = new TextBlock
        {
            Text = $"Options for {SettingsPages.Describe(page).Title} appear here when that feature ships.",
            TextWrapping = TextWrapping.Wrap,
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
        return text;
    }
}

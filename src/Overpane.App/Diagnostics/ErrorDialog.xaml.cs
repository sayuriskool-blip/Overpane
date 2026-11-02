using System.Runtime.InteropServices;
using System.Windows;

namespace Overpane.App.Diagnostics;

/// <summary>Shows unexpected-error details with a "Copy details" button (SHELL-083).</summary>
internal sealed partial class ErrorDialog : Window
{
    public ErrorDialog(string details, string? reportPath)
    {
        InitializeComponent();
        SummaryText.Text = reportPath is null
            ? "Overpane ran into an unexpected problem and kept running."
            : $"Overpane ran into an unexpected problem and kept running. A report was saved to:\n{reportPath}";
        DetailsBox.Text = details;
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText($"{SummaryText.Text}\n\n{DetailsBox.Text}");
            CopyButton.Content = "Copied";
        }
        catch (ExternalException)
        {
            // Clipboard is busy (another app holds it); the user can select and copy the text manually.
            CopyButton.Content = "Clipboard busy – try again";
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}

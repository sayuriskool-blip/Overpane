using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Overpane.Core.Startup;

namespace Overpane.App.Shell.Settings.Pages;

/// <summary>Version and quick access to the logs and settings folders (SHELL-070, NFR-010).</summary>
internal sealed partial class AboutPage : UserControl
{
    private readonly AppPaths _paths;

    public AboutPage(AppPaths paths)
    {
        _paths = paths;
        InitializeComponent();
        VersionText.Text = $"Version {DisplayVersion(AppHost.Version)}";
        LogsPathText.Text = paths.LogDirectory;
        SettingsPathText.Text = Path.GetDirectoryName(paths.SettingsFile);
    }

    private void OnOpenLogsClick(object sender, RoutedEventArgs e) => OpenFolder(_paths.LogDirectory);

    private void OnOpenSettingsFolderClick(object sender, RoutedEventArgs e) =>
        OpenFolder(Path.GetDirectoryName(_paths.SettingsFile)!);

    /// <summary>"0.1.0+6fa15657…" (SourceLink informational version) → "0.1.0 (6fa1565)".</summary>
    private static string DisplayVersion(string informational)
    {
        var plus = informational.IndexOf('+', StringComparison.Ordinal);
        if (plus < 0)
        {
            return informational;
        }

        var commit = informational[(plus + 1)..];
        return $"{informational[..plus]} ({commit[..Math.Min(7, commit.Length)]})";
    }

    private static void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true })?.Dispose();
    }
}

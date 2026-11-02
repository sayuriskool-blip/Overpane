using System.Windows;
using System.Windows.Controls;
using Overpane.Core.Settings;

namespace Overpane.App.Shell.Settings.Pages;

/// <summary>General settings (SHELL-070). Values persist now; their behavior is wired in M5 (SHELL-055, SHELL-090).</summary>
internal sealed partial class GeneralPage : UserControl
{
    private readonly SettingsService _settings;

    public GeneralPage(SettingsService settings)
    {
        _settings = settings;
        InitializeComponent();
        Refresh();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _settings.Changed += OnSettingsChanged;
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => _settings.Changed -= OnSettingsChanged;

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e) => Dispatcher.InvokeAsync(Refresh);

    private void Refresh()
    {
        var general = _settings.Current.General;
        StartWithWindowsBox.IsChecked = general.StartWithWindows;
        GameModeBox.IsChecked = general.GameModeDetection;
    }

    private void OnStartWithWindowsClick(object sender, RoutedEventArgs e)
    {
        var enabled = StartWithWindowsBox.IsChecked == true;
        _settings.Update(s => s.General.StartWithWindows = enabled);
    }

    private void OnGameModeClick(object sender, RoutedEventArgs e)
    {
        var enabled = GameModeBox.IsChecked == true;
        _settings.Update(s => s.General.GameModeDetection = enabled);
    }
}

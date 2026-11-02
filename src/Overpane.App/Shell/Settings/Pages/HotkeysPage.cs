using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Overpane.App.Shell.Hotkeys;
using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;

namespace Overpane.App.Shell.Settings.Pages;

/// <summary>
/// Hotkeys page (SHELL-032): one row per action, grouped by feature, each with a capture box, a clear button and an
/// inline warning for duplicates or chords Windows refused. Edits apply live through <see cref="SettingsService"/>.
/// </summary>
internal sealed class HotkeysPage : UserControl
{
    private const string IconFontKey = "IconFont";
    private static readonly Uri StylesUri = new("/Overpane;component/Shell/Settings/Pages/SettingsPageStyles.xaml", UriKind.Relative);

    private readonly SettingsService _settings;
    private readonly HotkeyService _hotkeys;
    private readonly Dictionary<HotkeyAction, Row> _rows = [];
    private bool _holdingSuspension;

    public HotkeysPage(SettingsService settings, HotkeyService hotkeys)
    {
        _settings = settings;
        _hotkeys = hotkeys;
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = StylesUri });
        Content = BuildContent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Refresh();
    }

    private StackPanel BuildContent()
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = "Shortcuts work in every app. Click a box and press the keys you want. Backspace removes a shortcut; Escape cancels.",
            Style = (Style)Resources["SecondaryText"],
            Margin = new Thickness(0, 0, 0, 4),
        });

        foreach (var group in HotkeyCatalog.All.Where(info => HotkeyCatalog.Available.Contains(info.Action)).GroupBy(info => info.Group))
        {
            panel.Children.Add(new TextBlock { Text = HotkeyCatalog.GroupTitle(group.Key), Style = (Style)Resources["SectionHeader"] });
            foreach (var info in group)
            {
                panel.Children.Add(BuildRow(info));
            }
        }

        return panel;
    }

    private Border BuildRow(HotkeyActionInfo info)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var name = new TextBlock { Text = info.Name };
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(name);
        labels.Children.Add(new TextBlock { Text = info.Description, Style = (Style)Resources["SecondaryText"] });
        grid.Children.Add(labels);

        var box = new HotkeyCaptureBox { Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(box, $"{info.Name} shortcut");
        AutomationProperties.SetLabeledBy(box, name);
        box.CaptureStarted += (_, _) => HoldSuspension(true);
        box.CaptureEnded += (_, _) => HoldSuspension(false);
        box.ChordCaptured += (_, chord) => _settings.Update(s => s.Hotkeys.Set(info.Action, chord));
        Grid.SetColumn(box, 1);
        grid.Children.Add(box);

        var clear = new Button
        {
            Content = "",
            Padding = new Thickness(9, 5, 9, 5),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Remove shortcut",
        };
        clear.SetResourceReference(FontFamilyProperty, IconFontKey);
        AutomationProperties.SetName(clear, $"Remove {info.Name} shortcut");
        clear.Click += (_, _) => _settings.Update(s => s.Hotkeys.Set(info.Action, KeyChord.None));
        Grid.SetColumn(clear, 2);
        grid.Children.Add(clear);

        var warning = new TextBlock
        {
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };
        warning.SetResourceReference(TextBlock.ForegroundProperty, "SystemFillColorCautionBrush");
        AutomationProperties.SetLiveSetting(warning, AutomationLiveSetting.Assertive);
        Grid.SetRow(warning, 1);
        Grid.SetColumnSpan(warning, 3);
        grid.Children.Add(warning);

        _rows[info.Action] = new Row(box, clear, warning);
        return new Border { Style = (Style)Resources["Card"], Child = grid };
    }

    /// <summary>Global hotkeys are released while any capture box is recording, so the chord reaches the box.</summary>
    private void HoldSuspension(bool hold)
    {
        if (hold == _holdingSuspension)
        {
            return;
        }

        _holdingSuspension = hold;
        if (hold)
        {
            _hotkeys.Suspend();
        }
        else
        {
            _hotkeys.Resume();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _settings.Changed += OnSettingsChanged;
        _hotkeys.RegistrationsChanged += OnRegistrationsChanged;
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _settings.Changed -= OnSettingsChanged;
        _hotkeys.RegistrationsChanged -= OnRegistrationsChanged;
        HoldSuspension(false);
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e) => Dispatcher.InvokeAsync(Refresh);

    private void OnRegistrationsChanged(object? sender, EventArgs e) => Dispatcher.InvokeAsync(Refresh);

    private void Refresh()
    {
        // Rows exist only for the actions this build implements; hidden ones must not raise conflicts either.
        var bindings = _settings.Current.Hotkeys.Available().ToList();
        var issues = HotkeyValidator.Validate(bindings);

        foreach (var (action, chord) in bindings)
        {
            var row = _rows[action];
            row.Box.Chord = chord;
            row.Clear.IsEnabled = !chord.IsNone;

            var message = _hotkeys.Failures.TryGetValue(action, out var failure)
                ? failure.Message
                : DescribeIssue(issues.FirstOrDefault(issue => issue.Action == action), chord);
            row.Warning.Text = message is null ? string.Empty : $"⚠ {message}";
            row.Warning.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private static string? DescribeIssue(HotkeyIssue? issue, KeyChord chord) => issue switch
    {
        { Kind: HotkeyIssueKind.Duplicate, ConflictsWith: { } other } =>
            $"{chord} is also assigned to “{HotkeyCatalog.Get(other).Name}”.",
        { Kind: HotkeyIssueKind.InvalidChord } => $"{chord} can't be a global shortcut. Add Ctrl, Alt, Shift or Win.",
        _ => null,
    };

    private sealed record Row(HotkeyCaptureBox Box, Button Clear, TextBlock Warning);
}

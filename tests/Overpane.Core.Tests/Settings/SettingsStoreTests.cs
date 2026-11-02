using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;

namespace Overpane.Core.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "overpane-tests", Guid.NewGuid().ToString("N"));

    private string SettingsPath => Path.Combine(_directory, SettingsStore.FileName);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Load_returns_defaults_when_file_missing()
    {
        var result = new SettingsStore(SettingsPath).Load();

        Assert.Equal(SettingsLoadStatus.CreatedDefaults, result.Status);
        Assert.Equal("Alt + Z", result.Settings.Hotkeys.ToggleAlwaysOnTop.ToString());
    }

    [Fact]
    public void Save_then_load_round_trips_values_SHELL_072()
    {
        var store = new SettingsStore(SettingsPath);
        var settings = new OverpaneSettings();
        settings.Hotkeys.ToggleGlass = KeyChord.Parse("Ctrl + Alt + Shift + G");
        settings.ChatGlass.GlassEnabled = false;
        settings.ChatGlass.BackgroundDimPercent = 30;
        settings.ChatGlass.Theme = ChatGlassTheme.Light;
        settings.ChatGlass.Placement = new ChatGlassPlacement { Left = -1800, Top = 40, Width = 900, Height = 1200, Maximized = true };
        settings.Pip.CropMode = CropVisibilityMode.AdditionalPipView;
        settings.Glass.BlurLevel = 4;
        settings.General.ExclusionList.Add("obs64");

        store.Save(settings);
        var result = store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
        Assert.Equal("Ctrl + Alt + Shift + G", result.Settings.Hotkeys.ToggleGlass.ToString());
        Assert.False(result.Settings.ChatGlass.GlassEnabled);
        Assert.Equal(30, result.Settings.ChatGlass.BackgroundDimPercent);
        Assert.Equal(ChatGlassTheme.Light, result.Settings.ChatGlass.Theme);
        var placement = Assert.IsType<ChatGlassPlacement>(result.Settings.ChatGlass.Placement);
        Assert.Equal((-1800, 40, 900, 1200, true), (placement.Left, placement.Top, placement.Width, placement.Height, placement.Maximized));
        Assert.Equal(CropVisibilityMode.AdditionalPipView, result.Settings.Pip.CropMode);
        Assert.Equal(4, result.Settings.Glass.BlurLevel);
        Assert.Equal("obs64", Assert.Single(result.Settings.General.ExclusionList));
        Assert.False(File.Exists(SettingsPath + ".tmp"));
    }

    [Fact]
    public void Saved_file_uses_readable_text_for_enums_and_hotkeys()
    {
        new SettingsStore(SettingsPath).Save(new OverpaneSettings());
        var json = File.ReadAllText(SettingsPath);

        Assert.Contains("\"togglePip\": \"Alt + Q\"", json, StringComparison.Ordinal);
        Assert.Contains("\"arrowPosition\": \"Center\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_fields_keep_defaults_and_unknown_fields_are_preserved_SHELL_072()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, """
            {
              "version": 1,
              "futureFeature": { "enabled": true },
              "pip": { "autoMove": true, "futurePipOption": 42 },
            }
            """);
        var store = new SettingsStore(SettingsPath);

        var loaded = store.Load().Settings;
        Assert.True(loaded.Pip.AutoMove);
        Assert.True(loaded.Pip.ReadMode); // absent from file → default
        Assert.Equal("Alt + Z", loaded.Hotkeys.ToggleAlwaysOnTop.ToString());

        store.Save(loaded);
        var json = File.ReadAllText(SettingsPath);
        Assert.Contains("futureFeature", json, StringComparison.Ordinal);
        Assert.Contains("futurePipOption", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Out_of_range_values_are_clamped_on_load()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, """
            {
              "toolbar": { "hoverTimeMs": 99999, "arrowThicknessPercent": 5 },
              "alwaysOnTop": { "borderWidthDip": 0, "borderColor": "red" },
              "pip": { "defaultSizePercent": 1000 },
              "glass": { "blurLevel": 50, "backgroundOpacityPercent": -3 }
            }
            """);

        var settings = new SettingsStore(SettingsPath).Load().Settings;

        Assert.Equal(ToolbarSettings.MaxHoverTimeMs, settings.Toolbar.HoverTimeMs);
        Assert.Equal(ToolbarSettings.MinArrowThicknessPercent, settings.Toolbar.ArrowThicknessPercent);
        Assert.Equal(AlwaysOnTopSettings.MinBorderWidthDip, settings.AlwaysOnTop.BorderWidthDip);
        Assert.Equal("#E81123", settings.AlwaysOnTop.BorderColor);
        Assert.Equal(PipSettings.MaxDefaultSizePercent, settings.Pip.DefaultSizePercent);
        Assert.Equal(GlassSettings.MaxBlurLevel, settings.Glass.BlurLevel);
        Assert.Equal(0, settings.Glass.BackgroundOpacityPercent);
    }

    [Fact]
    public void Invalid_hotkey_text_reads_as_unbound_without_resetting_other_settings()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, """
            { "hotkeys": { "togglePip": "Alt + Alt" }, "glass": { "blurLevel": 3 } }
            """);

        var result = new SettingsStore(SettingsPath).Load();

        Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
        Assert.True(result.Settings.Hotkeys.TogglePip.IsNone);
        Assert.Equal(3, result.Settings.Glass.BlurLevel);
    }

    [Fact]
    public void Corrupt_file_is_backed_up_and_defaults_returned_SHELL_072()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, "{ this is not json");

        var result = new SettingsStore(SettingsPath).Load();

        Assert.Equal(SettingsLoadStatus.RecoveredFromCorruptFile, result.Status);
        Assert.NotNull(result.BackupPath);
        Assert.True(File.Exists(result.BackupPath));
        Assert.Equal("{ this is not json", File.ReadAllText(result.BackupPath));
        Assert.True(result.Settings.Pip.LivePreview);
    }
}

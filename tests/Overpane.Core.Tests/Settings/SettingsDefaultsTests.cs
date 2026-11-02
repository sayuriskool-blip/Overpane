using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;

namespace Overpane.Core.Tests.Settings;

/// <summary>
/// Pins every user-facing default to the value the specs require. If one of these fails, either the
/// code drifted from the spec or the spec changed without the code: fix both together (AGENTS.md §5).
/// </summary>
public sealed class SettingsDefaultsTests
{
    private readonly OverpaneSettings _defaults = new();

    [Fact]
    public void Hotkey_defaults_match_SHELL_031()
    {
        var hotkeys = _defaults.Hotkeys;

        Assert.Equal("Alt + Z", hotkeys.ToggleAlwaysOnTop.ToString());
        Assert.Equal("Alt + Q", hotkeys.TogglePip.ToString());
        Assert.Equal("Alt + 1", hotkeys.ToggleInteract.ToString());

        Assert.True(hotkeys.DisableAlwaysOnTopForAll.IsNone);
        Assert.True(hotkeys.CropFromWindow.IsNone);
        Assert.True(hotkeys.ChooseCropRegion.IsNone);
        Assert.True(hotkeys.MinimizeAllPips.IsNone);
        Assert.True(hotkeys.MinimizeActivePip.IsNone);
        Assert.True(hotkeys.ToggleGlass.IsNone);
        Assert.True(hotkeys.TemporarilyDisableToolbar.IsNone);
    }

    [Fact]
    public void Bound_default_hotkeys_are_registrable_and_distinct()
    {
        var bound = _defaults.Hotkeys.All().Where(h => !h.Chord.IsNone).Select(h => h.Chord).ToList();

        Assert.All(bound, chord => Assert.True(chord.IsValidGlobalHotkey));
        Assert.Equal(bound.Count, bound.Distinct().Count());
    }

    [Fact]
    public void Toolbar_defaults_match_SHELL_020_021()
    {
        var toolbar = _defaults.Toolbar;

        Assert.True(toolbar.Enabled);
        Assert.Equal(500, toolbar.HoverTimeMs);
        Assert.Equal(ArrowPosition.Center, toolbar.ArrowPosition);
        Assert.False(toolbar.DisableArrowDrag);
        Assert.Equal(100, toolbar.ArrowThicknessPercent);
        Assert.False(toolbar.IntegrateWithMinimizeButton);
        Assert.True(toolbar.ShowPipButton);
        Assert.False(toolbar.ShowCropButton);
        Assert.True(toolbar.ShowAlwaysOnTopButton);
        Assert.False(toolbar.ShowGlassButton);
    }

    [Fact]
    public void AlwaysOnTop_defaults_match_AOT_010_011_021()
    {
        var aot = _defaults.AlwaysOnTop;

        Assert.True(aot.ShowBorder);
        Assert.Equal("#E81123", aot.BorderColor);
        Assert.Equal(3, aot.BorderWidthDip);
        Assert.Equal(100, aot.BorderOpacityPercent);
        Assert.False(aot.DisableWhenMaximizedByDefault);
        Assert.False(aot.ShowHotkeyNotification);
    }

    [Fact]
    public void Pip_defaults_match_PIP_and_CROP_specs()
    {
        var pip = _defaults.Pip;

        Assert.Equal(100, pip.DefaultSizePercent);
        Assert.False(pip.ShowOriginalWindow);
        Assert.True(pip.ShowTitleBar);
        Assert.True(pip.KeepScaleRatio);
        Assert.True(pip.HoverPreview);
        Assert.True(pip.LivePreview);
        Assert.True(pip.SmartDrag);
        Assert.True(pip.ReadMode);
        Assert.False(pip.AutoMove);
        Assert.Equal(CropVisibilityMode.HideOriginalWindow, pip.CropMode);
        Assert.Contains("chrome", pip.InteractApps);
        Assert.Contains("spotify", pip.InteractApps);
        Assert.Contains("notepad++", pip.InteractApps);
    }

    [Fact]
    public void Glass_defaults_match_GLASS_030()
    {
        var glass = _defaults.Glass;

        Assert.Equal(25, glass.BackgroundOpacityPercent);
        Assert.Equal(0, glass.BlurLevel);
        Assert.Equal(100, glass.ImagesOpacityPercent);
        Assert.Equal(100, glass.TextOpacityPercent);
        Assert.True(glass.FilterImages);
    }

    [Fact]
    public void General_defaults_match_SHELL_050_055_090()
    {
        var general = _defaults.General;

        Assert.True(general.StartWithWindows);
        Assert.True(general.GameModeDetection);
        Assert.Equal(ExclusionMode.ProcessAllExceptListed, general.ExclusionMode);
        Assert.Empty(general.ExclusionList);
    }
}

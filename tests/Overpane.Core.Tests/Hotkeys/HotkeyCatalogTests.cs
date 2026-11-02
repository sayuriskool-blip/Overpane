using Overpane.Core.Hotkeys;
using Overpane.Core.Settings;

namespace Overpane.Core.Tests.Hotkeys;

public sealed class HotkeyCatalogTests
{
    [Fact]
    public void Catalog_covers_every_action_exactly_once_SHELL_031()
    {
        var actions = HotkeyCatalog.All.Select(info => info.Action).ToList();

        Assert.Equal(Enum.GetValues<HotkeyAction>().Order(), actions.Order());
        Assert.Equal(actions.Count, actions.Distinct().Count());
    }

    [Fact]
    public void Catalog_is_ordered_by_group_so_sections_are_contiguous_SHELL_032()
    {
        var groups = HotkeyCatalog.All.Select(info => info.Group).ToList();
        var firstIndexOfEach = groups.Distinct().Select(g => groups.IndexOf(g)).ToList();
        var lastIndexOfEach = groups.Distinct().Select(g => groups.LastIndexOf(g)).ToList();

        // Every group's members are adjacent: the next group starts right after the previous one ends.
        for (var i = 1; i < firstIndexOfEach.Count; i++)
        {
            Assert.Equal(lastIndexOfEach[i - 1] + 1, firstIndexOfEach[i]);
        }
    }

    [Fact]
    public void Every_action_and_group_has_display_text()
    {
        Assert.All(HotkeyCatalog.All, info =>
        {
            Assert.False(string.IsNullOrWhiteSpace(info.Name));
            Assert.False(string.IsNullOrWhiteSpace(info.Description));
        });
        Assert.All(Enum.GetValues<HotkeyGroup>(), group => Assert.False(string.IsNullOrWhiteSpace(HotkeyCatalog.GroupTitle(group))));
    }

    [Fact]
    public void Settings_get_and_set_round_trip_every_action()
    {
        var settings = new HotkeySettings();
        var chord = KeyChord.Parse("Ctrl + Alt + Shift + F24");

        foreach (var action in Enum.GetValues<HotkeyAction>())
        {
            settings.Set(action, chord);
            Assert.Equal(chord, settings.Get(action));
            settings.Set(action, KeyChord.None);
            Assert.True(settings.Get(action).IsNone);
        }
    }

    [Fact]
    public void Settings_All_reports_bindings_by_action()
    {
        var all = new HotkeySettings().All().ToDictionary(b => b.Action, b => b.Chord);

        Assert.Equal("Alt + Z", all[HotkeyAction.ToggleAlwaysOnTop].ToString());
        Assert.Equal("Alt + Q", all[HotkeyAction.TogglePip].ToString());
        Assert.Equal("Alt + 1", all[HotkeyAction.ToggleInteract].ToString());
        Assert.Equal("Ctrl + Alt + G", all[HotkeyAction.ToggleGlass].ToString());
        Assert.Equal("Ctrl + Alt + C", all[HotkeyAction.ToggleChatGlassWindow].ToString());
    }

    [Fact]
    public void This_build_registers_only_the_ChatGlass_actions_CGG_004_005()
    {
        Assert.Equal(
            new[] { HotkeyAction.ToggleGlass, HotkeyAction.ToggleChatGlassWindow }.Order(),
            HotkeyCatalog.Available.Order());
        Assert.All(HotkeyCatalog.Available, action => Assert.Contains(HotkeyCatalog.All, info => info.Action == action));
    }

    [Fact]
    public void Available_bindings_are_the_implemented_actions_in_catalog_order()
    {
        var available = new HotkeySettings().Available().Select(binding => binding.Action).ToList();

        Assert.Equal([HotkeyAction.ToggleGlass, HotkeyAction.ToggleChatGlassWindow], available);
    }

    [Fact]
    public void Every_available_action_is_bound_by_default()
    {
        var defaults = new HotkeySettings();

        Assert.All(HotkeyCatalog.Available, action => Assert.True(defaults.Get(action).IsValidGlobalHotkey));
    }
}

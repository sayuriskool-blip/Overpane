using Overpane.Core.Hotkeys;

namespace Overpane.Core.Tests.Hotkeys;

public sealed class HotkeyValidatorTests
{
    private static readonly KeyChord AltZ = KeyChord.Parse("Alt + Z");
    private static readonly KeyChord AltQ = KeyChord.Parse("Alt + Q");

    [Fact]
    public void Distinct_valid_bindings_have_no_issues()
    {
        var issues = HotkeyValidator.Validate(
        [
            (HotkeyAction.ToggleAlwaysOnTop, AltZ),
            (HotkeyAction.TogglePip, AltQ),
            (HotkeyAction.ToggleGlass, KeyChord.None),
            (HotkeyAction.MinimizeAllPips, KeyChord.None),
        ]);

        Assert.Empty(issues);
    }

    [Fact]
    public void Duplicates_are_reported_on_both_actions_SHELL_032()
    {
        var issues = HotkeyValidator.Validate(
        [
            (HotkeyAction.ToggleAlwaysOnTop, AltZ),
            (HotkeyAction.TogglePip, AltQ),
            (HotkeyAction.ToggleGlass, AltZ),
        ]);

        Assert.Equal(2, issues.Count);
        Assert.Contains(new HotkeyIssue(HotkeyAction.ToggleAlwaysOnTop, HotkeyIssueKind.Duplicate, HotkeyAction.ToggleGlass), issues);
        Assert.Contains(new HotkeyIssue(HotkeyAction.ToggleGlass, HotkeyIssueKind.Duplicate, HotkeyAction.ToggleAlwaysOnTop), issues);
    }

    [Fact]
    public void Chords_without_modifiers_are_invalid_unless_function_keys_SHELL_032()
    {
        var issues = HotkeyValidator.Validate(
        [
            (HotkeyAction.ToggleAlwaysOnTop, KeyChord.Parse("Z")),
            (HotkeyAction.TogglePip, KeyChord.Parse("F8")),
        ]);

        var issue = Assert.Single(issues);
        Assert.Equal(new HotkeyIssue(HotkeyAction.ToggleAlwaysOnTop, HotkeyIssueKind.InvalidChord), issue);
    }

    [Fact]
    public void Unbound_actions_never_conflict()
    {
        var issues = HotkeyValidator.Validate(
        [
            (HotkeyAction.ToggleGlass, KeyChord.None),
            (HotkeyAction.MinimizeAllPips, KeyChord.None),
        ]);

        Assert.Empty(issues);
    }

    [Fact]
    public void FindConflict_reports_the_other_action_using_the_chord()
    {
        (HotkeyAction, KeyChord)[] bindings = [(HotkeyAction.ToggleAlwaysOnTop, AltZ), (HotkeyAction.TogglePip, AltQ)];

        Assert.Equal(HotkeyAction.ToggleAlwaysOnTop, HotkeyValidator.FindConflict(bindings, HotkeyAction.ToggleGlass, AltZ));
        Assert.Null(HotkeyValidator.FindConflict(bindings, HotkeyAction.ToggleAlwaysOnTop, AltZ));
        Assert.Null(HotkeyValidator.FindConflict(bindings, HotkeyAction.ToggleGlass, KeyChord.None));
    }
}

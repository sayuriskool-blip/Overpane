namespace Overpane.Core.Hotkeys;

/// <summary>Kind of problem with a hotkey binding.</summary>
public enum HotkeyIssueKind
{
    /// <summary>The chord cannot be registered globally (no modifier and not a function key, or a modifier-only key).</summary>
    InvalidChord,

    /// <summary>Another action is bound to the same chord.</summary>
    Duplicate,
}

/// <summary>A problem with one action's binding.</summary>
/// <param name="Action">The action whose binding has the problem.</param>
/// <param name="Kind">What is wrong.</param>
/// <param name="ConflictsWith">For <see cref="HotkeyIssueKind.Duplicate"/>: the other action using the same chord.</param>
public sealed record HotkeyIssue(HotkeyAction Action, HotkeyIssueKind Kind, HotkeyAction? ConflictsWith = null);

/// <summary>Pure validation of a set of hotkey bindings (SHELL-032).</summary>
public static class HotkeyValidator
{
    /// <summary>
    /// Finds invalid chords and duplicates. Unbound actions are never reported. For a duplicate, every action
    /// sharing the chord gets an issue pointing at the first other action (in catalog order) that uses it.
    /// </summary>
    public static IReadOnlyList<HotkeyIssue> Validate(IEnumerable<(HotkeyAction Action, KeyChord Chord)> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var bound = bindings.Where(b => !b.Chord.IsNone).ToList();
        var issues = new List<HotkeyIssue>();

        foreach (var (action, chord) in bound)
        {
            if (!chord.IsValidGlobalHotkey)
            {
                issues.Add(new HotkeyIssue(action, HotkeyIssueKind.InvalidChord));
                continue;
            }

            var conflict = bound
                .Where(b => b.Action != action && b.Chord == chord)
                .Select(b => (HotkeyAction?)b.Action)
                .FirstOrDefault();
            if (conflict is { } other)
            {
                issues.Add(new HotkeyIssue(action, HotkeyIssueKind.Duplicate, other));
            }
        }

        return issues;
    }

    /// <summary>
    /// The action (other than <paramref name="action"/>) already bound to <paramref name="chord"/>, if any.
    /// Used to warn while the user is capturing a new chord.
    /// </summary>
    public static HotkeyAction? FindConflict(
        IEnumerable<(HotkeyAction Action, KeyChord Chord)> bindings, HotkeyAction action, KeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        if (chord.IsNone)
        {
            return null;
        }

        foreach (var (other, otherChord) in bindings)
        {
            if (other != action && otherChord == chord)
            {
                return other;
            }
        }

        return null;
    }
}

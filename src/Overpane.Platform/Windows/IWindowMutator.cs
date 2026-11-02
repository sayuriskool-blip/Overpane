using Overpane.Core.Geometry;
using Overpane.Core.Journal;

namespace Overpane.Platform.Windows;

/// <summary>
/// The only sanctioned way to change another process's window (AGENTS.md §5, ADR-0005). Every operation records
/// the original state in the <see cref="WindowJournal"/> <em>before</em> applying the change, so the change can be
/// undone by this process, by the watchdog after a crash, or on the next startup. Repeating an operation never
/// overwrites the recorded original. Operations never block on a hung target.
/// </summary>
public interface IWindowMutator
{
    /// <summary>The journal backing this mutator.</summary>
    WindowJournal Journal { get; }

    /// <summary>
    /// Adds or removes the window from the topmost band without moving, sizing or activating it (AOT-002).
    /// Setting the window back to its recorded original clears the journal entry.
    /// </summary>
    MutationResult SetTopmost(nint hwnd, bool topmost);

    /// <summary>
    /// Makes the window layered (if it was not) and sets its constant alpha, preserving any original color key.
    /// Refuses per-pixel layered windows (<c>UpdateLayeredWindow</c>), whose content would be destroyed.
    /// </summary>
    MutationResult SetLayeredAlpha(nint hwnd, byte alpha);

    /// <summary>
    /// Sets the extended-style bits selected by <paramref name="mask"/> to those in <paramref name="value"/>.
    /// <c>WS_EX_TOPMOST</c> and <c>WS_EX_LAYERED</c> are owned by <see cref="SetTopmost"/> and
    /// <see cref="SetLayeredAlpha"/> and are rejected here.
    /// </summary>
    MutationResult SetExtendedStyleBits(nint hwnd, uint mask, uint value);

    /// <summary>Moves/sizes the window (physical screen pixels) without activating it; the original placement is recorded.</summary>
    MutationResult SetBounds(nint hwnd, PixelRect bounds);

    /// <summary>
    /// Removes (<c>false</c>) or restores (<c>true</c>) the window's taskbar button (PIP-020). Restoring only acts on
    /// buttons this mutator removed.
    /// </summary>
    MutationResult SetTaskbarTabVisible(nint hwnd, bool visible);

    /// <summary>Restores the original state recorded by one entry.</summary>
    RevertOutcome Revert(Guid entryId);

    /// <summary>Restores every recorded change of one window (optionally only of one kind), newest first.</summary>
    RevertSummary RevertAllFor(nint hwnd, JournalEntryKind? kind = null);

    /// <summary>Restores every recorded change of every window, newest first (SHELL-041).</summary>
    RevertSummary RevertAll();
}

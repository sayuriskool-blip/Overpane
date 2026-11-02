using Overpane.Core.Journal;

namespace Overpane.Platform.Windows;

/// <summary>Result of a <see cref="IWindowMutator"/> operation.</summary>
/// <param name="Succeeded">Whether the window now has the requested state.</param>
/// <param name="Entry">The journal entry holding the original state, or null when nothing needed recording.</param>
/// <param name="Win32Error">Win32 error code on failure (e.g. 5 = access denied for elevated targets, SHELL-060).</param>
/// <param name="Error">Human-readable failure reason.</param>
public readonly record struct MutationResult(bool Succeeded, JournalEntry? Entry, int Win32Error, string? Error)
{
    /// <summary>ERROR_ACCESS_DENIED: typically UIPI blocking a higher-integrity target (SHELL-060).</summary>
    public const int ErrorAccessDenied = 5;

    /// <summary>True when the failure was UIPI/access denied, i.e. the elevated helper is needed (ADR-0006).</summary>
    public bool NeedsElevation => !Succeeded && Win32Error == ErrorAccessDenied;

    internal static MutationResult Success(JournalEntry? entry) => new(true, entry, 0, null);

    internal static MutationResult Failure(string error, int win32Error = 0) => new(false, null, win32Error, error);
}

/// <summary>Outcome of reverting one journal entry.</summary>
public enum RevertOutcome
{
    /// <summary>The original state was restored and the entry removed.</summary>
    Reverted,

    /// <summary>The window no longer exists (or the handle was recycled); the entry was dropped.</summary>
    Stale,

    /// <summary>Restoring failed (hung or elevated window); the entry is kept for a later attempt.</summary>
    Failed,

    /// <summary>No such entry.</summary>
    NotFound,
}

/// <summary>Totals of a multi-entry revert or replay.</summary>
/// <param name="Reverted">Entries restored and removed.</param>
/// <param name="Stale">Entries whose window is gone; removed.</param>
/// <param name="Failed">Entries that could not be restored; kept in the journal.</param>
public readonly record struct RevertSummary(int Reverted, int Stale, int Failed)
{
    /// <summary>True when nothing was left unrestored.</summary>
    public bool Complete => Failed == 0;
}

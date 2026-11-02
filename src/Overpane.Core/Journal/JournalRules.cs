namespace Overpane.Core.Journal;

/// <summary>Pure rules for recording and reverting journal entries (ADR-0005).</summary>
public static class JournalRules
{
    private const int SwShowNormal = 1;
    private const int SwShowMinimized = 2;
    private const int SwShowNoActivate = 4;
    private const int SwShowMinNoActive = 7;

    /// <summary>
    /// Order in which entries must be reverted: newest first (LIFO), which is correct even when several entries
    /// touched overlapping state of the same window, except that <see cref="JournalEntryKind.Topmost"/> entries go
    /// last. Topmost is restored with an asynchronous <c>SetWindowPos</c>, and a later
    /// <c>SetWindowLong(GWL_EXSTYLE)</c> on the same window can cancel that still-pending request (KNOWLEDGE.md).
    /// Moving z-order last is safe because no other kind touches it: <c>WS_EX_TOPMOST</c> only changes through
    /// the topmost operation.
    /// </summary>
    public static IReadOnlyList<JournalEntry> RevertOrder(IEnumerable<JournalEntry> entries) =>
        [.. entries
            .OrderBy(e => e.Kind == JournalEntryKind.Topmost ? 1 : 0)
            .ThenByDescending(e => e.Sequence)];

    /// <summary>
    /// Bits of <paramref name="requestedMask"/> whose original value is not yet recorded by
    /// <paramref name="existing"/> extended-style entries of the same window. Each bit's <em>first</em> original
    /// is recorded exactly once; 0 means nothing new to record.
    /// </summary>
    public static uint UncoveredExtendedStyleMask(IEnumerable<ExtendedStyleOriginal> existing, uint requestedMask)
    {
        var covered = 0u;
        foreach (var original in existing)
        {
            covered |= original.Mask;
        }

        return requestedMask & ~covered;
    }

    /// <summary>
    /// Maps a restored show command to its non-activating equivalent so reverting placement never steals focus
    /// (SW_SHOWNORMAL → SW_SHOWNOACTIVATE, SW_SHOWMINIMIZED → SW_SHOWMINNOACTIVE). Others are unchanged.
    /// </summary>
    public static int NonActivatingShowCommand(int showCommand) => showCommand switch
    {
        SwShowNormal => SwShowNoActivate,
        SwShowMinimized => SwShowMinNoActive,
        _ => showCommand,
    };
}

using Overpane.Core.Geometry;
using Overpane.Core.Journal;
using Overpane.Core.Windows;

namespace Overpane.Core.Tests.Journal;

public sealed class WindowJournalTests : IDisposable
{
    private static readonly WindowIdentity Notepad = new(0x1234, 100, 133_000_000_000_000_000);
    private static readonly WindowIdentity Chrome = new(0x5678, 200, 133_000_000_000_000_001);

    private readonly TempDirectory _dir = new();

    private string JournalPath => _dir.Combine("journal.json");

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Missing_file_opens_empty()
    {
        var journal = WindowJournal.Open(JournalPath);

        Assert.Equal(JournalLoadStatus.Missing, journal.LoadStatus);
        Assert.Equal(0, journal.Count);
    }

    [Fact]
    public void Entries_survive_reopen_with_all_original_state_SHELL_080()
    {
        var placement = new PlacementOriginal(3, 2, new PixelRect(10, 20, 810, 620), new PixelPoint(-1, -1), new PixelPoint(-8, -8));
        var layered = new LayeredOriginal(WasLayered: true, HadAttributes: true, ColorKey: 0x00FF00FF, Alpha: 200, Flags: 3);
        var journal = WindowJournal.Open(JournalPath);
        journal.AddOrGetExisting(JournalEntry.ForTopmost(Notepad, wasTopmost: false));
        journal.AddOrGetExisting(JournalEntry.ForPlacement(Notepad, placement));
        journal.AddOrGetExisting(JournalEntry.ForLayered(Chrome, layered));
        journal.AddOrGetExisting(JournalEntry.ForTaskbarTab(Chrome, wasInTaskbar: true));
        journal.AddOrGetExisting(JournalEntry.ForExtendedStyle(Chrome, mask: 0x20, originalBits: 0));

        var reopened = WindowJournal.Open(JournalPath);

        Assert.Equal(JournalLoadStatus.Loaded, reopened.LoadStatus);
        Assert.Equal(journal.Snapshot(), reopened.Snapshot());
        var restoredPlacement = reopened.Find(Notepad, JournalEntryKind.Placement)!.Placement;
        Assert.Equal(placement, restoredPlacement);
        Assert.Equal(Notepad, reopened.Find(Notepad, JournalEntryKind.Topmost)!.Target);
    }

    [Fact]
    public void Second_change_of_same_kind_keeps_the_first_original()
    {
        var journal = WindowJournal.Open(JournalPath);

        var (first, firstAdded) = journal.AddOrGetExisting(JournalEntry.ForTopmost(Notepad, wasTopmost: false));
        var (second, secondAdded) = journal.AddOrGetExisting(JournalEntry.ForTopmost(Notepad, wasTopmost: true));

        Assert.True(firstAdded);
        Assert.False(secondAdded);
        Assert.Same(first, second);
        Assert.False(Assert.Single(journal.Snapshot()).WasTopmost);
    }

    [Fact]
    public void Extended_style_records_only_bits_not_already_recorded()
    {
        var journal = WindowJournal.Open(JournalPath);

        journal.AddOrGetExisting(JournalEntry.ForExtendedStyle(Notepad, mask: 0b0011, originalBits: 0b0001));
        var (overlap, added) = journal.AddOrGetExisting(JournalEntry.ForExtendedStyle(Notepad, mask: 0b0110, originalBits: 0b0110));
        var (covered, coveredAdded) = journal.AddOrGetExisting(JournalEntry.ForExtendedStyle(Notepad, mask: 0b0001, originalBits: 0b0000));

        Assert.True(added);
        Assert.Equal(new ExtendedStyleOriginal(0b0100, 0b0100), overlap.ExtendedStyle);
        Assert.False(coveredAdded);
        Assert.Equal(0b0011u, covered.ExtendedStyle!.Mask);
        Assert.Equal(2, journal.Count);
    }

    [Fact]
    public void Same_handle_in_a_different_process_instance_is_a_different_window()
    {
        var journal = WindowJournal.Open(JournalPath);
        var recycled = Notepad with { ProcessId = 999, ProcessStartTime = 5 };

        journal.AddOrGetExisting(JournalEntry.ForTopmost(Notepad, wasTopmost: false));
        var (_, added) = journal.AddOrGetExisting(JournalEntry.ForTopmost(recycled, wasTopmost: false));

        Assert.True(added);
        Assert.Single(journal.EntriesFor(Notepad));
        Assert.Single(journal.EntriesFor(recycled));
    }

    [Fact]
    public void Remove_persists_and_sequence_keeps_increasing_after_reopen()
    {
        var journal = WindowJournal.Open(JournalPath);
        var (a, _) = journal.AddOrGetExisting(JournalEntry.ForTopmost(Notepad, wasTopmost: false));
        var (b, _) = journal.AddOrGetExisting(JournalEntry.ForTopmost(Chrome, wasTopmost: false));

        Assert.True(journal.Remove(a.Id));
        Assert.False(journal.Remove(a.Id));

        var reopened = WindowJournal.Open(JournalPath);
        Assert.Equal(b.Id, Assert.Single(reopened.Snapshot()).Id);
        var (c, _) = reopened.AddOrGetExisting(JournalEntry.ForTaskbarTab(Notepad, wasInTaskbar: true));
        Assert.True(c.Sequence > b.Sequence);
        Assert.False(File.Exists(JournalPath + ".tmp"));
    }

    [Fact]
    public void Entry_without_its_original_state_is_rejected()
    {
        var journal = WindowJournal.Open(JournalPath);
        var broken = JournalEntry.ForTopmost(Notepad, wasTopmost: false) with { WasTopmost = null };

        Assert.Throws<ArgumentException>(() => journal.AddOrGetExisting(broken));
    }

    [Fact]
    public void Corrupt_file_is_backed_up_and_journal_starts_empty()
    {
        File.WriteAllText(JournalPath, "{ not json");

        var journal = WindowJournal.Open(JournalPath);

        Assert.Equal(JournalLoadStatus.RecoveredFromCorruptFile, journal.LoadStatus);
        Assert.Equal(0, journal.Count);
        Assert.NotNull(journal.BackupPath);
        Assert.Equal("{ not json", File.ReadAllText(journal.BackupPath));
    }

    [Fact]
    public void One_damaged_entry_does_not_discard_the_others_NFR_001()
    {
        var journal = WindowJournal.Open(JournalPath);
        journal.AddOrGetExisting(JournalEntry.ForTopmost(Notepad, wasTopmost: false));
        journal.AddOrGetExisting(JournalEntry.ForTopmost(Chrome, wasTopmost: false));
        // Damage only the first entry (Notepad's) so it can no longer be deserialized.
        const string kind = "\"kind\": \"Topmost\"";
        var json = File.ReadAllText(JournalPath);
        var first = json.IndexOf(kind, StringComparison.Ordinal);
        File.WriteAllText(JournalPath, json[..first] + "\"kind\": \"NoSuchKind\"" + json[(first + kind.Length)..]);

        var reopened = WindowJournal.Open(JournalPath);

        Assert.Equal(JournalLoadStatus.Loaded, reopened.LoadStatus);
        Assert.Equal(1, reopened.SkippedEntries);
        Assert.Equal(Chrome, Assert.Single(reopened.Snapshot()).Target);
    }
}

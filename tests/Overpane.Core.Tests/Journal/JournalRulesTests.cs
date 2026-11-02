using Overpane.Core.Journal;
using Overpane.Core.Windows;

namespace Overpane.Core.Tests.Journal;

public sealed class JournalRulesTests
{
    private static readonly WindowIdentity Target = new(0x10, 1, 1);

    [Fact]
    public void Revert_order_is_newest_first_ADR_0005()
    {
        var entries = new[]
        {
            JournalEntry.ForTaskbarTab(Target, true) with { Sequence = 1 },
            JournalEntry.ForExtendedStyle(Target, 0x20, 0) with { Sequence = 3 },
            JournalEntry.ForTaskbarTab(Target, true) with { Sequence = 2 },
        };

        Assert.Equal([3L, 2L, 1L], JournalRules.RevertOrder(entries).Select(e => e.Sequence));
    }

    [Fact]
    public void Topmost_entries_are_reverted_last_so_a_style_write_cannot_cancel_them_AOT_002()
    {
        var entries = new[]
        {
            JournalEntry.ForExtendedStyle(Target, 0x20, 0) with { Sequence = 1 },
            JournalEntry.ForTopmost(Target, false) with { Sequence = 3 },
            JournalEntry.ForTaskbarTab(Target, true) with { Sequence = 2 },
            JournalEntry.ForTopmost(Target with { Handle = 0x20 }, false) with { Sequence = 4 },
        };

        var order = JournalRules.RevertOrder(entries);

        Assert.Equal([2L, 1L, 4L, 3L], order.Select(e => e.Sequence));
        Assert.All(order.Skip(2), e => Assert.Equal(JournalEntryKind.Topmost, e.Kind));
    }

    [Theory]
    [InlineData(0u, 0b1111u, 0b1111u)]
    [InlineData(0b0011u, 0b0110u, 0b0100u)]
    [InlineData(0b0111u, 0b0011u, 0u)]
    public void Uncovered_mask_excludes_bits_already_recorded(uint coveredMask, uint requested, uint expected)
    {
        ExtendedStyleOriginal[] existing = coveredMask == 0 ? [] : [new ExtendedStyleOriginal(coveredMask, 0)];

        Assert.Equal(expected, JournalRules.UncoveredExtendedStyleMask(existing, requested));
    }

    [Theory]
    [InlineData(1, 4)] // SW_SHOWNORMAL -> SW_SHOWNOACTIVATE
    [InlineData(2, 7)] // SW_SHOWMINIMIZED -> SW_SHOWMINNOACTIVE
    [InlineData(3, 3)] // SW_SHOWMAXIMIZED has no non-activating form
    [InlineData(0, 0)]
    public void Restored_show_command_never_activates(int original, int expected)
    {
        Assert.Equal(expected, JournalRules.NonActivatingShowCommand(original));
    }
}

using System.Drawing;
using Microsoft.Extensions.Logging.Abstractions;
using Overpane.Core.Geometry;
using Overpane.Core.Journal;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Windows;

public sealed class WindowMutatorTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly TestWindow _window = new();
    private readonly WindowMutator _mutator;

    public WindowMutatorTests()
    {
        _mutator = new WindowMutator(WindowJournal.Open(_dir.Combine("journal.json")), NullLogger<WindowMutator>.Instance);
    }

    private nint Hwnd => _window.Handle;

    public void Dispose()
    {
        _mutator.RevertAll();
        _window.Dispose();
        _dir.Dispose();
    }

    [Fact]
    public void Topmost_is_journaled_before_apply_and_reverted_AOT_002_SHELL_080()
    {
        var result = _mutator.SetTopmost(Hwnd, true);

        Assert.True(result.Succeeded);
        Assert.Equal(JournalEntryKind.Topmost, result.Entry!.Kind);
        Assert.False(result.Entry.WasTopmost);
        WindowProbe.WaitUntil(() => WindowProbe.IsTopmost(Hwnd), "the window is topmost");
        Assert.Equal(1, WindowJournal.Open(_mutator.Journal.FilePath).Count); // persisted, not just in memory

        var summary = _mutator.RevertAll();

        Assert.Equal(new RevertSummary(1, 0, 0), summary);
        WindowProbe.WaitUntil(() => !WindowProbe.IsTopmost(Hwnd), "the window is no longer topmost");
        Assert.Equal(0, _mutator.Journal.Count);
    }

    [Fact]
    public void Setting_topmost_back_to_original_clears_the_entry()
    {
        _mutator.SetTopmost(Hwnd, true);
        var result = _mutator.SetTopmost(Hwnd, false);

        Assert.True(result.Succeeded);
        Assert.Null(result.Entry);
        Assert.Equal(0, _mutator.Journal.Count);
        WindowProbe.WaitUntil(() => !WindowProbe.IsTopmost(Hwnd), "the window is no longer topmost");
    }

    [Fact]
    public void Requesting_the_current_state_records_nothing()
    {
        var result = _mutator.SetTopmost(Hwnd, false);

        Assert.True(result.Succeeded);
        Assert.Null(result.Entry);
        Assert.Equal(0, _mutator.Journal.Count);
    }

    [Fact]
    public void Layered_alpha_on_plain_window_is_removed_again_on_revert()
    {
        Assert.False(WindowProbe.IsLayered(Hwnd));

        var result = _mutator.SetLayeredAlpha(Hwnd, 128);

        Assert.True(result.Succeeded);
        Assert.True(WindowProbe.IsLayered(Hwnd));
        Assert.Equal(128, WindowProbe.LayeredAttributes(Hwnd).Alpha);

        _mutator.RevertAllFor(Hwnd, JournalEntryKind.LayeredAlpha);

        Assert.False(WindowProbe.IsLayered(Hwnd));
        Assert.Equal(0, _mutator.Journal.Count);
    }

    [Fact]
    public void Already_layered_window_gets_its_exact_attributes_back_and_keeps_its_color_key()
    {
        _window.Invoke(form =>
        {
            form.Opacity = 0.8;
            form.TransparencyKey = Color.Magenta;
        });
        var original = WindowProbe.LayeredAttributes(Hwnd);
        Assert.True((original.Flags & 0x1) != 0, "precondition: WinForms set a color key");

        Assert.True(_mutator.SetLayeredAlpha(Hwnd, 50).Succeeded);

        var during = WindowProbe.LayeredAttributes(Hwnd);
        Assert.Equal(50, during.Alpha);
        Assert.Equal(original.ColorKey, during.ColorKey);
        Assert.True((during.Flags & 0x1) != 0, "color key preserved while transparent");

        _mutator.RevertAll();

        Assert.True(WindowProbe.IsLayered(Hwnd));
        Assert.Equal(original, WindowProbe.LayeredAttributes(Hwnd));
    }

    [Fact]
    public void Repeated_changes_keep_the_first_original()
    {
        _mutator.SetLayeredAlpha(Hwnd, 100);
        var second = _mutator.SetLayeredAlpha(Hwnd, 30);

        Assert.True(second.Succeeded);
        Assert.False(second.Entry!.Layered!.WasLayered);
        Assert.Equal(30, WindowProbe.LayeredAttributes(Hwnd).Alpha);
        Assert.Single(_mutator.Journal.Snapshot());

        _mutator.RevertAll();

        Assert.False(WindowProbe.IsLayered(Hwnd));
    }

    [Fact]
    public void Extended_style_bits_are_set_and_restored()
    {
        Assert.Equal(0u, WindowProbe.ExStyle(Hwnd) & WindowProbe.WsExTransparent);

        Assert.True(_mutator.SetExtendedStyleBits(Hwnd, WindowProbe.WsExTransparent, WindowProbe.WsExTransparent).Succeeded);
        Assert.NotEqual(0u, WindowProbe.ExStyle(Hwnd) & WindowProbe.WsExTransparent);

        _mutator.RevertAll();

        Assert.Equal(0u, WindowProbe.ExStyle(Hwnd) & WindowProbe.WsExTransparent);
    }

    [Fact]
    public void Topmost_and_layered_bits_cannot_be_set_as_plain_extended_style()
    {
        Assert.Throws<ArgumentException>(() => _mutator.SetExtendedStyleBits(Hwnd, NativeWindowState.ExTopmost, 0));
        Assert.Throws<ArgumentException>(() => _mutator.SetExtendedStyleBits(Hwnd, NativeWindowState.ExLayered, 0));
    }

    [Fact]
    public void Bounds_change_is_reverted_to_the_original_placement()
    {
        var originalBounds = _window.Invoke(f => f.Bounds);

        Assert.True(_mutator.SetBounds(Hwnd, PixelRect.FromOriginAndSize(260, 240, 500, 300)).Succeeded);
        WindowProbe.WaitUntil(() => _window.Invoke(f => f.Bounds) == new Rectangle(260, 240, 500, 300), "the window moved");

        _mutator.RevertAll();

        WindowProbe.WaitUntil(() => _window.Invoke(f => f.Bounds) == originalBounds, "the window is back where it was");
    }

    [Fact]
    public void Taskbar_button_removal_is_journaled_and_restore_clears_it_PIP_020()
    {
        var hide = _mutator.SetTaskbarTabVisible(Hwnd, false);
        Assert.True(hide.Succeeded, hide.Error);
        Assert.True(hide.Entry!.WasInTaskbar);

        var show = _mutator.SetTaskbarTabVisible(Hwnd, true);

        Assert.True(show.Succeeded, show.Error);
        Assert.Equal(0, _mutator.Journal.Count);
    }

    [Fact]
    public void Restoring_a_taskbar_button_that_was_never_removed_does_nothing()
    {
        var result = _mutator.SetTaskbarTabVisible(Hwnd, true);

        Assert.True(result.Succeeded);
        Assert.Null(result.Entry);
    }

    [Fact]
    public void Revert_all_for_one_kind_leaves_other_kinds_alone()
    {
        _mutator.SetTopmost(Hwnd, true);
        _mutator.SetLayeredAlpha(Hwnd, 90);

        var summary = _mutator.RevertAllFor(Hwnd, JournalEntryKind.LayeredAlpha);

        Assert.Equal(1, summary.Reverted);
        Assert.False(WindowProbe.IsLayered(Hwnd));
        Assert.Equal(JournalEntryKind.Topmost, Assert.Single(_mutator.Journal.Snapshot()).Kind);
    }

    [Fact]
    public void Destroyed_window_cannot_be_mutated()
    {
        nint gone;
        using (var temporary = new TestWindow("short-lived"))
        {
            gone = temporary.Handle;
        }

        var result = _mutator.SetTopmost(gone, true);

        Assert.False(result.Succeeded);
        Assert.Equal(0, _mutator.Journal.Count);
    }

    [Fact]
    public void Revert_of_unknown_entry_reports_not_found()
    {
        Assert.Equal(RevertOutcome.NotFound, _mutator.Revert(Guid.NewGuid()));
    }
}

using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Overpane.Core.Journal;
using Overpane.Core.Startup;
using Overpane.Platform.Recovery;
using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests.Recovery;

public sealed class JournalReplayTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly AppPaths _paths;

    public JournalReplayTests()
    {
        _paths = new AppPaths(_dir.Path, _dir.Path);
    }

    public void Dispose() => _dir.Dispose();

    private WindowMutator NewMutator() =>
        new(WindowJournal.Open(_paths.JournalFile), NullLogger<WindowMutator>.Instance);

    [Fact]
    public void Replay_by_another_journal_instance_restores_every_change_SHELL_082()
    {
        using var window = new TestWindow();
        var mutator = NewMutator(); // plays the role of the process that later "crashed"
        // Back-to-back on purpose: the style write must not cancel the still-pending async topmost request.
        Assert.True(mutator.SetTopmost(window.Handle, true).Succeeded);
        Assert.True(mutator.SetLayeredAlpha(window.Handle, 120).Succeeded);
        WindowProbe.WaitUntil(() => WindowProbe.IsTopmost(window.Handle), "the window is topmost");

        var survivor = WindowJournal.Open(_paths.JournalFile);
        var summary = new JournalReplayer(survivor, NullLogger.Instance).Replay();

        Assert.Equal(new RevertSummary(2, 0, 0), summary);
        Assert.False(WindowProbe.IsLayered(window.Handle));
        WindowProbe.WaitUntil(() => !WindowProbe.IsTopmost(window.Handle), "the window is no longer topmost");
        Assert.Equal(0, WindowJournal.Open(_paths.JournalFile).Count);
    }

    [Fact]
    public void Entries_of_destroyed_windows_are_dropped_not_applied_ADR_0005()
    {
        var mutator = NewMutator();
        using (var window = new TestWindow())
        {
            Assert.True(mutator.SetTopmost(window.Handle, true).Succeeded);
            Assert.True(mutator.SetExtendedStyleBits(window.Handle, WindowProbe.WsExTransparent, WindowProbe.WsExTransparent).Succeeded);
        }

        var summary = new JournalReplayer(WindowJournal.Open(_paths.JournalFile), NullLogger.Instance).Replay();

        Assert.Equal(new RevertSummary(0, 2, 0), summary);
        Assert.Equal(0, WindowJournal.Open(_paths.JournalFile).Count);
    }

    [Fact]
    public void Replaying_twice_is_harmless()
    {
        using var window = new TestWindow();
        Assert.True(NewMutator().SetLayeredAlpha(window.Handle, 60).Succeeded);

        var first = new JournalReplayer(WindowJournal.Open(_paths.JournalFile), NullLogger.Instance).Replay();
        var second = new JournalReplayer(WindowJournal.Open(_paths.JournalFile), NullLogger.Instance).Replay();

        Assert.Equal(1, first.Reverted);
        Assert.Equal(default, second);
        Assert.False(WindowProbe.IsLayered(window.Handle));
    }

    [Fact]
    public async Task Watchdog_restores_windows_after_its_parent_is_killed_SHELL_081()
    {
        using var window = new TestWindow();
        using var parent = StartDummyParent();
        Assert.True(NewMutator().SetTopmost(window.Handle, true).Succeeded);
        WindowProbe.WaitUntil(() => WindowProbe.IsTopmost(window.Handle), "the window is topmost");

        var watchdog = Task.Run(() => Watchdog.WaitAndRecover(parent.Id, _paths, NullLogger.Instance));

        await Task.Delay(600, TestContext.Current.CancellationToken);
        Assert.False(watchdog.IsCompleted, "the watchdog must wait while the parent is alive");
        Assert.True(WindowProbe.IsTopmost(window.Handle));

        parent.Kill(entireProcessTree: true);
        var result = await watchdog.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(WatchdogOutcome.Recovered, result.Outcome);
        Assert.Equal(1, result.Replay.Reverted);
        WindowProbe.WaitUntil(() => !WindowProbe.IsTopmost(window.Handle), "the window is restored");
        Assert.Equal(0, WindowJournal.Open(_paths.JournalFile).Count);
    }

    [Fact]
    public async Task Watchdog_does_nothing_after_a_clean_shutdown()
    {
        using var window = new TestWindow();
        using var parent = StartDummyParent();
        var mutator = NewMutator();
        Assert.True(mutator.SetTopmost(window.Handle, true).Succeeded);
        File.WriteAllText(_paths.CleanShutdownMarkerFile, string.Empty);

        var watchdog = Task.Run(() => Watchdog.WaitAndRecover(parent.Id, _paths, NullLogger.Instance));
        parent.Kill(entireProcessTree: true);
        var result = await watchdog.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(WatchdogOutcome.CleanShutdown, result.Outcome);
        Assert.True(WindowProbe.IsTopmost(window.Handle));
        Assert.Equal(1, WindowJournal.Open(_paths.JournalFile).Count);
        mutator.RevertAll();
    }

    [Fact]
    public void Parent_already_gone_or_pid_recycled_means_recover_immediately()
    {
        using var window = new TestWindow();
        Assert.True(NewMutator().SetLayeredAlpha(window.Handle, 77).Succeeded);

        // Our own (live) process stands in for "a different process now owns that id".
        var result = Watchdog.WaitAndRecover(
            Environment.ProcessId, _paths, NullLogger.Instance, "Overpane-not-this-process", TestContext.Current.CancellationToken);

        Assert.Equal(WatchdogOutcome.Recovered, result.Outcome);
        Assert.False(WindowProbe.IsLayered(window.Handle));
    }

    [Fact]
    public void Waiting_can_be_cancelled()
    {
        using var parent = StartDummyParent();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(TimeSpan.FromMilliseconds(300));

        var result = Watchdog.WaitAndRecover(parent.Id, _paths, NullLogger.Instance, cancellationToken: cts.Token);

        Assert.Equal(WatchdogOutcome.Cancelled, result.Outcome);
        parent.Kill(entireProcessTree: true);
    }

    private static Process StartDummyParent() =>
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 60 127.0.0.1")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        })!;
}

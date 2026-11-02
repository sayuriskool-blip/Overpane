using Overpane.Core.Startup;

namespace Overpane.Core.Tests.Startup;

public sealed class LaunchOptionsTests
{
    [Fact]
    public void No_arguments_is_normal_mode()
    {
        Assert.True(LaunchOptions.TryParse([], out var options, out var error));
        Assert.Equal(LaunchMode.Normal, options.Mode);
        Assert.Null(error);
    }

    [Fact]
    public void Watchdog_arguments_round_trip_SHELL_081()
    {
        Assert.True(LaunchOptions.TryParse(LaunchOptions.WatchdogArguments(4242), out var options, out _));
        Assert.Equal(LaunchMode.Watchdog, options.Mode);
        Assert.Equal(4242, options.ParentProcessId);
    }

    [Fact]
    public void Restore_all_is_recognized()
    {
        Assert.True(LaunchOptions.TryParse(["--restore-all"], out var options, out _));
        Assert.Equal(LaunchMode.RestoreAll, options.Mode);
    }

    [Fact]
    public void Elevated_helper_carries_pipe_and_token()
    {
        Assert.True(LaunchOptions.TryParse(["--elevated-helper", "pipe-1", "secret"], out var options, out _));
        Assert.Equal(LaunchMode.ElevatedHelper, options.Mode);
        Assert.Equal("pipe-1", options.PipeName);
        Assert.Equal("secret", options.PipeToken);
    }

    [Theory]
    [InlineData("--watchdog")]
    [InlineData("--watchdog", "abc")]
    [InlineData("--watchdog", "-5")]
    [InlineData("--watchdog", "12", "extra")]
    [InlineData("--restore-all", "now")]
    [InlineData("--elevated-helper", "pipe")]
    [InlineData("--bogus")]
    public void Malformed_arguments_are_rejected_with_a_message(params string[] args)
    {
        Assert.False(LaunchOptions.TryParse(args, out _, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }
}

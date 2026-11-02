using Microsoft.Extensions.Logging;
using Overpane.Core.Diagnostics;

namespace Overpane.Core.Tests.Diagnostics;

public sealed class RollingFileLoggerProviderTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Writes_level_category_message_and_exception_NFR_010()
    {
        using (var provider = new RollingFileLoggerProvider(_dir.Path))
        {
            var logger = provider.CreateLogger("Overpane.Test");
            logger.LogWarning("Window {Hwnd} vanished", 0x1234);
            logger.LogError(new InvalidOperationException("boom"), "Failed");
        }

        var text = File.ReadAllText(_dir.Combine("overpane.log"));
        Assert.Contains("[WRN] Overpane.Test: Window 4660 vanished", text, StringComparison.Ordinal);
        Assert.Contains("[ERR] Overpane.Test: Failed", text, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException: boom", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Respects_minimum_level()
    {
        using (var provider = new RollingFileLoggerProvider(_dir.Path, minimumLevel: LogLevel.Warning))
        {
            var logger = provider.CreateLogger("C");
            logger.LogInformation("hidden");
            logger.LogWarning("shown");
        }

        var text = File.ReadAllText(_dir.Combine("overpane.log"));
        Assert.DoesNotContain("hidden", text, StringComparison.Ordinal);
        Assert.Contains("shown", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Rolls_at_size_limit_and_keeps_only_retained_files()
    {
        using (var provider = new RollingFileLoggerProvider(_dir.Path, maxFileBytes: 1024, retainedFiles: 2))
        {
            var logger = provider.CreateLogger("C");
            for (var i = 0; i < 200; i++)
            {
                logger.LogInformation("line {Index} {Padding}", i, new string('x', 40));
            }
        }

        var files = Directory.GetFiles(_dir.Path).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(["overpane.1.log", "overpane.2.log", "overpane.log"], files);
        Assert.All(files, f => Assert.True(new FileInfo(_dir.Combine(f!)).Length < 2048));
        Assert.Contains("line 199", File.ReadAllText(_dir.Combine("overpane.log")), StringComparison.Ordinal);
    }

    [Fact]
    public void Writes_after_dispose_are_ignored()
    {
        var provider = new RollingFileLoggerProvider(_dir.Path);
        var logger = provider.CreateLogger("C");
        provider.Dispose();

        logger.LogError("after dispose");

        Assert.False(File.Exists(_dir.Combine("overpane.log")));
    }
}

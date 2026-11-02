using Overpane.Platform.Windows;

namespace Overpane.Platform.Tests;

/// <summary>A unique temporary directory deleted on dispose.</summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "overpane-platform-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}

/// <summary>Reads real window state and waits for asynchronous window changes.</summary>
internal static class WindowProbe
{
    public const uint WsExTransparent = 0x20;

    public static uint ExStyle(nint hwnd)
    {
        Assert.True(NativeWindowState.TryReadExStyle(hwnd, out var exStyle));
        return exStyle;
    }

    public static bool IsTopmost(nint hwnd) => (ExStyle(hwnd) & NativeWindowState.ExTopmost) != 0;

    public static bool IsLayered(nint hwnd) => (ExStyle(hwnd) & NativeWindowState.ExLayered) != 0;

    public static (uint ColorKey, byte Alpha, uint Flags) LayeredAttributes(nint hwnd)
    {
        Assert.True(NativeWindowState.TryReadLayeredAttributes(hwnd, out var key, out var alpha, out var flags));
        return (key, alpha, flags);
    }

    /// <summary>Polls until <paramref name="condition"/> holds (positioning is asynchronous by design).</summary>
    public static void WaitUntil(Func<bool> condition, string what, int timeoutMs = 3000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 > deadline)
            {
                Assert.Fail($"Timed out waiting until {what}.");
            }

            Thread.Sleep(15);
        }
    }
}

namespace Overpane.Platform;

/// <summary>Feature checks for OS behavior that differs between Windows 10 and 11.</summary>
public static class OsCapabilities
{
    /// <summary>Windows 11 (build 22000+): rounded window corners, <c>DWMWA_WINDOW_CORNER_PREFERENCE</c> (AOT-012).</summary>
    public static bool IsWindows11 => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    /// <summary>Windows 10 2004 (build 19041+): <c>WDA_EXCLUDEFROMCAPTURE</c> (PIP-051, GLASS-010).</summary>
    public static bool SupportsExcludeFromCapture => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);

    /// <summary>
    /// Borderless Windows.Graphics.Capture (<c>IsBorderRequired = false</c>): Windows 11, or Windows 10 build 20348+ (GLASS-020).
    /// </summary>
    public static bool SupportsBorderlessCapture => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348);
}

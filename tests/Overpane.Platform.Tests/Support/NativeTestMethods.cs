using System.Runtime.InteropServices;

namespace Overpane.Platform.Tests.Support;

/// <summary>Test-only Win32 queries used to verify outcomes independently of the code under test.</summary>
internal static class NativeTestMethods
{
    public const uint EventSystemForeground = 0x0003;
    public const int ObjIdWindow = 0;
    public const int ChildIdSelf = 0;

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    /// <summary>Raises a WinEvent exactly as the system does, so hook handling can be tested in any environment.</summary>
    [DllImport("user32.dll")]
    public static extern void NotifyWinEvent(uint eventId, nint hwnd, int idObject, int idChild);
}

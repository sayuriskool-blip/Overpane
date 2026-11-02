using System.Runtime.InteropServices;

namespace Overpane.Platform.Tests.Support;

/// <summary>Test-only Win32 queries used to verify outcomes independently of the code under test.</summary>
internal static class NativeTestMethods
{
    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();
}

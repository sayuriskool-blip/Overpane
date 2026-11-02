namespace Overpane.Core.Windows;

/// <summary>Win32 window style bits (<c>GWL_STYLE</c>) used by the pure window rules.</summary>
public static class WindowStyles
{
    public const uint Popup = 0x8000_0000;
    public const uint Child = 0x4000_0000;
    public const uint Visible = 0x1000_0000;

    /// <summary><c>WS_CAPTION</c> = <c>WS_BORDER | WS_DLGFRAME</c>.</summary>
    public const uint Caption = 0x00C0_0000;
    public const uint SysMenu = 0x0008_0000;
    public const uint ThickFrame = 0x0004_0000;
    public const uint MinimizeBox = 0x0002_0000;
    public const uint MaximizeBox = 0x0001_0000;
}

/// <summary>Win32 extended window style bits (<c>GWL_EXSTYLE</c>) used by the pure window rules.</summary>
public static class WindowExStyles
{
    public const uint Topmost = 0x0000_0008;
    public const uint Transparent = 0x0000_0020;
    public const uint ToolWindow = 0x0000_0080;
    public const uint AppWindow = 0x0004_0000;
    public const uint Layered = 0x0008_0000;
    public const uint NoActivate = 0x0800_0000;
}

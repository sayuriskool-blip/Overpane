using Overpane.Core.Geometry;

namespace Overpane.Core.Windows;

/// <summary>
/// Point-in-time facts about a top-level window, gathered by <c>Overpane.Platform.Windows.WindowInspector</c>.
/// Pure data so eligibility (SHELL-001/002) and other rules can be unit-tested without Windows APIs.
/// </summary>
public sealed record WindowSnapshot
{
    /// <summary>The HWND value.</summary>
    public required nint Handle { get; init; }

    /// <summary>Window class name (e.g. <c>Chrome_WidgetWin_1</c>).</summary>
    public string ClassName { get; init; } = string.Empty;

    /// <summary>Window title (may be empty).</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Owning process id.</summary>
    public uint ProcessId { get; init; }

    /// <summary>Full path of the owning process image; null when the process cannot be queried.</summary>
    public string? ProcessImagePath { get; init; }

    /// <summary>Process image file name without extension (e.g. <c>chrome</c>); null when unknown.</summary>
    public string? ProcessName =>
        string.IsNullOrEmpty(ProcessImagePath) ? null : Path.GetFileNameWithoutExtension(ProcessImagePath);

    /// <summary><c>GWL_STYLE</c> bits (see <see cref="WindowStyles"/>).</summary>
    public uint Style { get; init; }

    /// <summary><c>GWL_EXSTYLE</c> bits (see <see cref="WindowExStyles"/>).</summary>
    public uint ExStyle { get; init; }

    /// <summary>Owner window (<c>GW_OWNER</c>), or 0.</summary>
    public nint OwnerHandle { get; init; }

    /// <summary>Whether the owner window is visible. Hidden owners (VB6/Delphi/framework "application" windows) do not
    /// make their owned main windows ineligible.</summary>
    public bool IsOwnerVisible { get; init; }

    /// <summary><c>IsWindowVisible</c>.</summary>
    public bool IsVisible { get; init; }

    /// <summary>DWM cloaked (other virtual desktop, suspended UWP app, shell-hidden).</summary>
    public bool IsCloaked { get; init; }

    /// <summary><c>IsIconic</c>.</summary>
    public bool IsMinimized { get; init; }

    /// <summary><c>IsZoomed</c>.</summary>
    public bool IsMaximized { get; init; }

    /// <summary>True when the window is its own root ancestor (a top-level window, not a child).</summary>
    public bool IsRoot { get; init; }

    /// <summary>Visible bounds in physical pixels (<c>DWMWA_EXTENDED_FRAME_BOUNDS</c>, falling back to the window rect).</summary>
    public PixelRect Bounds { get; init; }

    /// <summary>Window DPI (96 = 100%).</summary>
    public uint Dpi { get; init; }

    /// <summary>True when the window belongs to the Overpane process itself.</summary>
    public bool IsOwnProcess { get; init; }

    /// <summary>True when every bit of <paramref name="bits"/> is set in <see cref="Style"/>.</summary>
    public bool HasStyle(uint bits) => (Style & bits) == bits;

    /// <summary>True when every bit of <paramref name="bits"/> is set in <see cref="ExStyle"/>.</summary>
    public bool HasExStyle(uint bits) => (ExStyle & bits) == bits;
}

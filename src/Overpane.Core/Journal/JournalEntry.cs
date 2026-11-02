using System.Text.Json.Serialization;
using Overpane.Core.Geometry;
using Overpane.Core.Windows;

namespace Overpane.Core.Journal;

/// <summary>What a journal entry changed on a foreign window (SHELL-080).</summary>
public enum JournalEntryKind
{
    /// <summary>Topmost z-band membership (AOT-002). Original in <see cref="JournalEntry.WasTopmost"/>.</summary>
    Topmost,

    /// <summary>Layered-window alpha (PiP hidden original, Glass). Original in <see cref="JournalEntry.Layered"/>.</summary>
    LayeredAlpha,

    /// <summary>Extended-style bits other than topmost/layered. Original in <see cref="JournalEntry.ExtendedStyle"/>.</summary>
    ExtendedStyle,

    /// <summary>Position, size and show state. Original in <see cref="JournalEntry.Placement"/>.</summary>
    Placement,

    /// <summary>Taskbar button removed. Original in <see cref="JournalEntry.WasInTaskbar"/>.</summary>
    TaskbarTab,
}

/// <summary>Original layered state of a window before Overpane set its alpha.</summary>
/// <param name="WasLayered">Whether <c>WS_EX_LAYERED</c> was set.</param>
/// <param name="HadAttributes">Whether <c>GetLayeredWindowAttributes</c> returned values (false for per-pixel layered windows).</param>
/// <param name="ColorKey">Original color key (COLORREF).</param>
/// <param name="Alpha">Original constant alpha.</param>
/// <param name="Flags">Original <c>LWA_*</c> flags.</param>
public sealed record LayeredOriginal(bool WasLayered, bool HadAttributes, uint ColorKey, byte Alpha, uint Flags);

/// <summary>Original values of the extended-style bits in <paramref name="Mask"/>.</summary>
/// <param name="Mask">The bits this entry owns.</param>
/// <param name="Bits">Their original values (only bits inside <paramref name="Mask"/> are meaningful).</param>
public sealed record ExtendedStyleOriginal(uint Mask, uint Bits);

/// <summary>Original <c>WINDOWPLACEMENT</c> of a window (workspace coordinates, as Win32 reports them).</summary>
/// <param name="ShowCommand">Original <c>SW_*</c> show command.</param>
/// <param name="Flags">Original <c>WPF_*</c> flags.</param>
/// <param name="NormalBounds">Restored-state bounds.</param>
/// <param name="MinPosition">Minimized position.</param>
/// <param name="MaxPosition">Maximized position.</param>
public sealed record PlacementOriginal(int ShowCommand, uint Flags, PixelRect NormalBounds, PixelPoint MinPosition, PixelPoint MaxPosition);

/// <summary>
/// One reversible change Overpane made to a foreign window, recorded <em>before</em> the change is applied
/// (write-ahead, ADR-0005). Exactly one of the "original" payloads is set, matching <see cref="Kind"/>.
/// </summary>
public sealed record JournalEntry
{
    /// <summary>Stable id used to revert this entry.</summary>
    public required Guid Id { get; init; }

    /// <summary>Monotonic order of recording, assigned by <see cref="WindowJournal"/>; reverts run newest first.</summary>
    public long Sequence { get; init; }

    /// <summary>The window (and owning process instance) that was changed.</summary>
    [JsonConverter(typeof(WindowIdentityJsonConverter))]
    public required WindowIdentity Target { get; init; }

    /// <summary>What was changed.</summary>
    public required JournalEntryKind Kind { get; init; }

    /// <summary>When the entry was recorded.</summary>
    public required DateTime CreatedUtc { get; init; }

    /// <summary>The change was applied by the elevated helper; reverting needs elevation too (ADR-0006, M5).</summary>
    public bool RequiresElevation { get; init; }

    public bool? WasTopmost { get; init; }

    public LayeredOriginal? Layered { get; init; }

    public ExtendedStyleOriginal? ExtendedStyle { get; init; }

    public PlacementOriginal? Placement { get; init; }

    public bool? WasInTaskbar { get; init; }

    /// <summary>True when the payload matching <see cref="Kind"/> is present and the target is usable.</summary>
    public bool IsWellFormed => Target.IsValid && Kind switch
    {
        JournalEntryKind.Topmost => WasTopmost is not null,
        JournalEntryKind.LayeredAlpha => Layered is not null,
        JournalEntryKind.ExtendedStyle => ExtendedStyle is { Mask: not 0 },
        JournalEntryKind.Placement => Placement is not null,
        JournalEntryKind.TaskbarTab => WasInTaskbar is not null,
        _ => false,
    };

    public static JournalEntry ForTopmost(WindowIdentity target, bool wasTopmost) =>
        Create(target, JournalEntryKind.Topmost) with { WasTopmost = wasTopmost };

    public static JournalEntry ForLayered(WindowIdentity target, LayeredOriginal original) =>
        Create(target, JournalEntryKind.LayeredAlpha) with { Layered = original };

    public static JournalEntry ForExtendedStyle(WindowIdentity target, uint mask, uint originalBits) =>
        Create(target, JournalEntryKind.ExtendedStyle) with { ExtendedStyle = new ExtendedStyleOriginal(mask, originalBits & mask) };

    public static JournalEntry ForPlacement(WindowIdentity target, PlacementOriginal original) =>
        Create(target, JournalEntryKind.Placement) with { Placement = original };

    public static JournalEntry ForTaskbarTab(WindowIdentity target, bool wasInTaskbar) =>
        Create(target, JournalEntryKind.TaskbarTab) with { WasInTaskbar = wasInTaskbar };

    private static JournalEntry Create(WindowIdentity target, JournalEntryKind kind) => new()
    {
        Id = Guid.NewGuid(),
        Target = target,
        Kind = kind,
        CreatedUtc = DateTime.UtcNow,
    };
}

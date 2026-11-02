using Microsoft.Extensions.Logging;
using Overpane.Core.Geometry;
using Overpane.Core.Journal;
using Overpane.Core.Windows;

namespace Overpane.Platform.Windows;

/// <summary>
/// Journaled, non-blocking mutations of foreign windows (SHELL-080, ADR-0005). See <see cref="IWindowMutator"/>.
/// Thread-safe through <see cref="WindowJournal"/>; intended to be called from the UI thread.
/// </summary>
public sealed class WindowMutator(WindowJournal journal, ILogger<WindowMutator> logger) : IWindowMutator
{
    private const uint LwaColorKey = 0x1;
    private const uint LwaAlpha = 0x2;

    /// <summary>Sentinel for "the call failed but Win32 reported no error code".</summary>
    private const int FailedWithoutCode = -1;

    /// <inheritdoc />
    public WindowJournal Journal { get; } = journal;

    /// <inheritdoc />
    public MutationResult SetTopmost(nint hwnd, bool topmost)
    {
        if (!TryIdentify(hwnd, out var target, out var failure))
        {
            return failure;
        }

        if (!NativeWindowState.TryReadExStyle(hwnd, out var exStyle))
        {
            return MutationResult.Failure("Could not read the window's style.");
        }

        var isTopmost = (exStyle & NativeWindowState.ExTopmost) != 0;
        var existing = Journal.Find(target, JournalEntryKind.Topmost);

        if (existing is null && isTopmost == topmost)
        {
            return MutationResult.Success(null); // Already in the requested state; nothing to undo later.
        }

        if (existing is not null && existing.WasTopmost == topmost)
        {
            // Returning to the recorded original: apply, then the entry has nothing left to undo.
            if (!NativeWindowState.TrySetTopmost(hwnd, topmost, out var revertError))
            {
                return MutationResult.Failure("Could not change the window's topmost state.", revertError);
            }

            Journal.Remove(existing.Id);
            return MutationResult.Success(null);
        }

        return Apply(
            JournalEntry.ForTopmost(target, isTopmost),
            () => NativeWindowState.TrySetTopmost(hwnd, topmost, out var error) ? 0 : Fail(error),
            "Could not change the window's topmost state.");
    }

    /// <inheritdoc />
    public MutationResult SetLayeredAlpha(nint hwnd, byte alpha)
    {
        if (!TryIdentify(hwnd, out var target, out var failure) || !TryEnsureResponsive(hwnd, out failure))
        {
            return failure;
        }

        if (!NativeWindowState.TryReadExStyle(hwnd, out var exStyle))
        {
            return MutationResult.Failure("Could not read the window's style.");
        }

        var original = Journal.Find(target, JournalEntryKind.LayeredAlpha)?.Layered;
        if (original is null)
        {
            var wasLayered = (exStyle & NativeWindowState.ExLayered) != 0;
            uint key = 0, flags = 0;
            byte currentAlpha = 255;
            if (wasLayered && !NativeWindowState.TryReadLayeredAttributes(hwnd, out key, out currentAlpha, out flags))
            {
                // Per-pixel layered (UpdateLayeredWindow) windows have no attributes; setting some would wipe their content.
                return MutationResult.Failure("The window draws its own transparency (per-pixel layered); alpha cannot be applied safely.");
            }

            original = new LayeredOriginal(wasLayered, wasLayered, key, currentAlpha, flags);
        }

        var applyFlags = LwaAlpha | (original.Flags & LwaColorKey);
        var result = Apply(
            JournalEntry.ForLayered(target, original),
            () =>
            {
                if ((exStyle & NativeWindowState.ExLayered) == 0 &&
                    !NativeWindowState.TryWriteExStyle(hwnd, exStyle | NativeWindowState.ExLayered, out var styleError))
                {
                    return Fail(styleError);
                }

                return NativeWindowState.TrySetLayeredAttributes(hwnd, original.ColorKey, alpha, applyFlags, out var error) ? 0 : Fail(error);
            },
            "Could not make the window transparent.",
            undoOnFailure: true);

        if (result.Succeeded)
        {
            JournalReverter.ReassertTopmost(Journal, target);
        }

        return result;
    }

    /// <inheritdoc />
    public MutationResult SetExtendedStyleBits(nint hwnd, uint mask, uint value)
    {
        if ((mask & (NativeWindowState.ExTopmost | NativeWindowState.ExLayered)) != 0)
        {
            throw new ArgumentException("WS_EX_TOPMOST and WS_EX_LAYERED are managed by SetTopmost and SetLayeredAlpha.", nameof(mask));
        }

        if (mask == 0)
        {
            return MutationResult.Success(null);
        }

        if (!TryIdentify(hwnd, out var target, out var failure) || !TryEnsureResponsive(hwnd, out failure))
        {
            return failure;
        }

        if (!NativeWindowState.TryReadExStyle(hwnd, out var current))
        {
            return MutationResult.Failure("Could not read the window's style.");
        }

        var updated = (current & ~mask) | (value & mask);
        var result = Apply(
            JournalEntry.ForExtendedStyle(target, mask, current),
            () =>
            {
                if (updated == current)
                {
                    return 0;
                }

                if (!NativeWindowState.TryWriteExStyle(hwnd, updated, out var error))
                {
                    return Fail(error);
                }

                NativeWindowState.NotifyFrameChanged(hwnd);
                return 0;
            },
            "Could not change the window's style.");

        if (result.Succeeded && updated != current)
        {
            JournalReverter.ReassertTopmost(Journal, target);
        }

        return result;
    }

    /// <inheritdoc />
    public MutationResult SetBounds(nint hwnd, PixelRect bounds)
    {
        if (bounds.IsEmpty)
        {
            throw new ArgumentException("Bounds must have a positive size.", nameof(bounds));
        }

        if (!TryIdentify(hwnd, out var target, out var failure))
        {
            return failure;
        }

        if (!NativeWindowState.TryReadPlacement(hwnd, out var placement))
        {
            return MutationResult.Failure("Could not read the window's placement.");
        }

        return Apply(
            JournalEntry.ForPlacement(target, placement),
            () => NativeWindowState.TrySetBounds(hwnd, bounds, out var error) ? 0 : Fail(error),
            "Could not move the window.");
    }

    /// <inheritdoc />
    public MutationResult SetTaskbarTabVisible(nint hwnd, bool visible)
    {
        if (!TryIdentify(hwnd, out var target, out var failure))
        {
            return failure;
        }

        var existing = Journal.Find(target, JournalEntryKind.TaskbarTab);
        if (visible)
        {
            if (existing is null)
            {
                return MutationResult.Success(null); // Only restore buttons we removed.
            }

            if (!NativeWindowState.TrySetTaskbarTab(hwnd, visible: true, out var addError))
            {
                return MutationResult.Failure("Could not restore the taskbar button.", addError);
            }

            Journal.Remove(existing.Id);
            return MutationResult.Success(null);
        }

        return Apply(
            JournalEntry.ForTaskbarTab(target, wasInTaskbar: true),
            () => NativeWindowState.TrySetTaskbarTab(hwnd, visible: false, out var error) ? 0 : Fail(error),
            "Could not hide the taskbar button.");
    }

    /// <inheritdoc />
    public RevertOutcome Revert(Guid entryId)
    {
        var entry = Journal.Snapshot().FirstOrDefault(e => e.Id == entryId);
        return entry is null ? RevertOutcome.NotFound : JournalReverter.Revert(Journal, entry, logger);
    }

    /// <inheritdoc />
    public RevertSummary RevertAllFor(nint hwnd, JournalEntryKind? kind = null) =>
        JournalReverter.RevertAll(
            Journal,
            Journal.Snapshot().Where(e => e.Target.Handle == hwnd && (kind is null || e.Kind == kind)),
            logger);

    /// <inheritdoc />
    public RevertSummary RevertAll()
    {
        var summary = JournalReverter.RevertAll(Journal, Journal.Snapshot(), logger);
        if (summary.Reverted + summary.Stale + summary.Failed > 0)
        {
            logger.LogInformation(
                "Restored all windows: {Reverted} reverted, {Stale} already gone, {Failed} failed",
                summary.Reverted, summary.Stale, summary.Failed);
        }

        return summary;
    }

    /// <summary>
    /// Write-ahead core: journal first, then apply. If applying fails, the journal is rolled back (a newly added
    /// entry is removed; with <paramref name="undoOnFailure"/>, partial changes are reverted through the entry).
    /// </summary>
    private MutationResult Apply(JournalEntry entry, Func<int> apply, string failureMessage, bool undoOnFailure = false)
    {
        JournalEntry recorded;
        bool added;
        try
        {
            (recorded, added) = Journal.AddOrGetExisting(entry);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // NFR-001: never change a window whose original state could not be persisted.
            logger.LogError(ex, "Journal write failed; {Kind} change to window 0x{Hwnd:X} not applied", entry.Kind, entry.Target.Handle);
            return MutationResult.Failure("Could not record the window's original state.");
        }

        var error = apply();
        if (error == 0)
        {
            return MutationResult.Success(recorded);
        }

        if (added)
        {
            if (undoOnFailure)
            {
                JournalReverter.Revert(Journal, recorded, logger);
            }

            Journal.Remove(recorded.Id);
        }

        var code = error == FailedWithoutCode ? 0 : error;
        logger.LogWarning("{Kind} change to window 0x{Hwnd:X} failed (Win32 error {Error})", entry.Kind, entry.Target.Handle, code);
        return MutationResult.Failure(failureMessage, code);
    }

    private static int Fail(int win32Error) => win32Error == 0 ? FailedWithoutCode : win32Error;

    private static bool TryIdentify(nint hwnd, out WindowIdentity target, out MutationResult failure)
    {
        WindowIdentityQuery.TryGet(hwnd, out target);
        if (target.IsValid)
        {
            failure = default;
            return true;
        }

        failure = MutationResult.Failure("The window no longer exists.");
        return false;
    }

    private static bool TryEnsureResponsive(nint hwnd, out MutationResult failure)
    {
        if (NativeWindowState.IsHung(hwnd))
        {
            failure = MutationResult.Failure("The window is not responding.");
            return false;
        }

        failure = default;
        return true;
    }
}

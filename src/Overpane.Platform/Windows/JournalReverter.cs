using Microsoft.Extensions.Logging;
using Overpane.Core.Journal;
using Overpane.Core.Windows;

namespace Overpane.Platform.Windows;

/// <summary>Applies the inverse of journal entries and maintains the journal accordingly (ADR-0005).</summary>
internal static class JournalReverter
{
    /// <summary>Reverts <paramref name="entries"/> newest first, removing reverted and stale entries from the journal.</summary>
    public static RevertSummary RevertAll(WindowJournal journal, IEnumerable<JournalEntry> entries, ILogger logger)
    {
        int reverted = 0, stale = 0, failed = 0;
        foreach (var entry in JournalRules.RevertOrder(entries))
        {
            switch (Revert(journal, entry, logger))
            {
                case RevertOutcome.Reverted:
                    reverted++;
                    break;
                case RevertOutcome.Stale:
                    stale++;
                    break;
                case RevertOutcome.Failed:
                    failed++;
                    break;
            }
        }

        return new RevertSummary(reverted, stale, failed);
    }

    /// <summary>Reverts one entry: restores the original if the window is still the same instance, otherwise drops it.</summary>
    public static RevertOutcome Revert(WindowJournal journal, JournalEntry entry, ILogger logger)
    {
        if (!NativeWindowState.IsLive(entry.Target))
        {
            journal.Remove(entry.Id);
            logger.LogDebug("Dropped stale {Kind} entry for window 0x{Hwnd:X} (window gone)", entry.Kind, entry.Target.Handle);
            return RevertOutcome.Stale;
        }

        if (TryRestore(entry, out var error))
        {
            journal.Remove(entry.Id);
            if (entry.Kind is JournalEntryKind.LayeredAlpha or JournalEntryKind.ExtendedStyle)
            {
                ReassertTopmost(journal, entry.Target);
            }

            logger.LogDebug("Reverted {Kind} for window 0x{Hwnd:X}", entry.Kind, entry.Target.Handle);
            return RevertOutcome.Reverted;
        }

        logger.LogWarning(
            "Could not revert {Kind} for window 0x{Hwnd:X} (pid {Pid}): {Error}; entry kept for a later attempt",
            entry.Kind, entry.Target.Handle, entry.Target.ProcessId, error);
        return RevertOutcome.Failed;
    }

    /// <summary>
    /// Re-posts the topmost state that a still-active journal entry wants for <paramref name="target"/>. Call it
    /// after every <c>SetWindowLong(GWL_EXSTYLE)</c> on a window: the style write can cancel an asynchronous
    /// <c>SetWindowPos</c> z-order request that is still pending for that window, silently losing Always on Top
    /// (KNOWLEDGE.md, AOT-002). Re-posting is idempotent; the last request wins.
    /// </summary>
    internal static void ReassertTopmost(WindowJournal journal, WindowIdentity target)
    {
        if (journal.Find(target, JournalEntryKind.Topmost) is { WasTopmost: { } wasTopmost })
        {
            NativeWindowState.TrySetTopmost(target.Handle, !wasTopmost, out _);
        }
    }

    private static bool TryRestore(JournalEntry entry, out string error)
    {
        var hwnd = entry.Target.Handle;
        int win32;

        // Topmost uses async positioning and is safe on hung windows; everything else sends messages synchronously.
        if (entry.Kind != JournalEntryKind.Topmost && NativeWindowState.IsHung(hwnd))
        {
            error = "window is not responding";
            return false;
        }

        switch (entry.Kind)
        {
            case JournalEntryKind.Topmost:
                if (NativeWindowState.TrySetTopmost(hwnd, entry.WasTopmost!.Value, out win32))
                {
                    error = string.Empty;
                    return true;
                }

                break;

            case JournalEntryKind.LayeredAlpha:
                var layered = entry.Layered!;
                if (layered.WasLayered)
                {
                    if (!layered.HadAttributes ||
                        NativeWindowState.TrySetLayeredAttributes(hwnd, layered.ColorKey, layered.Alpha, layered.Flags, out win32))
                    {
                        error = string.Empty;
                        return true;
                    }

                    break;
                }

                if (!NativeWindowState.TryReadExStyle(hwnd, out var exStyle))
                {
                    win32 = 0;
                    break;
                }

                if (NativeWindowState.TryWriteExStyle(hwnd, exStyle & ~NativeWindowState.ExLayered, out win32))
                {
                    NativeWindowState.Redraw(hwnd);
                    error = string.Empty;
                    return true;
                }

                break;

            case JournalEntryKind.ExtendedStyle:
                var original = entry.ExtendedStyle!;
                if (!NativeWindowState.TryReadExStyle(hwnd, out var current))
                {
                    win32 = 0;
                    break;
                }

                if (NativeWindowState.TryWriteExStyle(hwnd, (current & ~original.Mask) | (original.Bits & original.Mask), out win32))
                {
                    NativeWindowState.NotifyFrameChanged(hwnd);
                    error = string.Empty;
                    return true;
                }

                break;

            case JournalEntryKind.Placement:
                if (NativeWindowState.TryWritePlacement(hwnd, entry.Placement!, out win32))
                {
                    error = string.Empty;
                    return true;
                }

                break;

            case JournalEntryKind.TaskbarTab:
                if (NativeWindowState.TrySetTaskbarTab(hwnd, entry.WasInTaskbar!.Value, out win32))
                {
                    error = string.Empty;
                    return true;
                }

                break;

            default:
                error = $"unknown entry kind {entry.Kind}";
                return false;
        }

        error = win32 == 0 ? "the window rejected the change" : $"Win32 error {win32}";
        return false;
    }
}

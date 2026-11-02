using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Overpane.Core.Windows;

namespace Overpane.Core.Journal;

/// <summary>Outcome of <see cref="WindowJournal.Open"/>.</summary>
public enum JournalLoadStatus
{
    /// <summary>No journal file existed (nothing to recover).</summary>
    Missing,

    /// <summary>The file was read; malformed individual entries (if any) were skipped.</summary>
    Loaded,

    /// <summary>The file was unreadable as a whole; it was backed up and the journal starts empty.</summary>
    RecoveredFromCorruptFile,
}

/// <summary>
/// The write-ahead window-state journal (SHELL-080, ADR-0005). Every entry describes how to undo one change to a
/// foreign window. The whole journal is rewritten atomically (temp file + replace) on every change so that a crash
/// at any moment leaves either the old or the new state on disk. Thread-safe.
/// </summary>
public sealed class WindowJournal
{
    private readonly Lock _gate = new();
    private readonly List<JournalEntry> _entries;
    private long _lastSequence;

    private WindowJournal(string filePath, List<JournalEntry> entries, JournalLoadStatus status, int skippedEntries, string? backupPath)
    {
        FilePath = filePath;
        _entries = entries;
        _lastSequence = entries.Count == 0 ? 0 : entries.Max(e => e.Sequence);
        LoadStatus = status;
        SkippedEntries = skippedEntries;
        BackupPath = backupPath;
    }

    /// <summary>Absolute path of the journal file.</summary>
    public string FilePath { get; }

    /// <summary>How the journal was loaded.</summary>
    public JournalLoadStatus LoadStatus { get; }

    /// <summary>Malformed entries skipped while loading (each could not be reverted anyway).</summary>
    public int SkippedEntries { get; }

    /// <summary>Copy of a corrupt file, when <see cref="LoadStatus"/> is <see cref="JournalLoadStatus.RecoveredFromCorruptFile"/>.</summary>
    public string? BackupPath { get; }

    /// <summary>Number of open (not yet reverted) entries.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>Opens (loads) the journal at <paramref name="filePath"/>. Never throws for bad content.</summary>
    public static WindowJournal Open(string filePath)
    {
        var path = Path.GetFullPath(filePath);
        if (!File.Exists(path))
        {
            return new WindowJournal(path, [], JournalLoadStatus.Missing, 0, null);
        }

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (IOException)
        {
            return new WindowJournal(path, [], JournalLoadStatus.RecoveredFromCorruptFile, 0, null);
        }

        try
        {
            var (entries, skipped) = Parse(json);
            return new WindowJournal(path, entries, JournalLoadStatus.Loaded, skipped, null);
        }
        catch (JsonException)
        {
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var backup = $"{path}.corrupt-{stamp}";
            File.Copy(path, backup, overwrite: true);
            return new WindowJournal(path, [], JournalLoadStatus.RecoveredFromCorruptFile, 0, backup);
        }
    }

    /// <summary>Open entries in recording order.</summary>
    public IReadOnlyList<JournalEntry> Snapshot()
    {
        lock (_gate)
        {
            return [.. _entries];
        }
    }

    /// <summary>Open entries for one window instance, in recording order.</summary>
    public IReadOnlyList<JournalEntry> EntriesFor(WindowIdentity target)
    {
        lock (_gate)
        {
            return [.. _entries.Where(e => e.Target.IsSameInstanceAs(target))];
        }
    }

    /// <summary>The oldest open entry of <paramref name="kind"/> for <paramref name="target"/>, if any.</summary>
    public JournalEntry? Find(WindowIdentity target, JournalEntryKind kind)
    {
        lock (_gate)
        {
            return _entries.FirstOrDefault(e => e.Kind == kind && e.Target.IsSameInstanceAs(target));
        }
    }

    /// <summary>
    /// Records <paramref name="entry"/> unless the window already has an entry that holds the original for the same
    /// state, so the <em>first</em> original always wins. For <see cref="JournalEntryKind.ExtendedStyle"/>, only the
    /// bits not already recorded are added. Returns the entry now responsible for that state and whether a new
    /// entry was persisted. Throws if the journal file cannot be written: callers must not apply the change then.
    /// </summary>
    public (JournalEntry Entry, bool Added) AddOrGetExisting(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!entry.IsWellFormed)
        {
            throw new ArgumentException("Journal entry is missing its original state.", nameof(entry));
        }

        lock (_gate)
        {
            var sameWindow = _entries.Where(e => e.Target.IsSameInstanceAs(entry.Target)).ToList();

            if (entry.Kind == JournalEntryKind.ExtendedStyle)
            {
                var existing = sameWindow.Where(e => e.Kind == JournalEntryKind.ExtendedStyle).ToList();
                var uncovered = JournalRules.UncoveredExtendedStyleMask(existing.Select(e => e.ExtendedStyle!), entry.ExtendedStyle!.Mask);
                if (uncovered == 0)
                {
                    return (existing[0], false);
                }

                entry = entry with { ExtendedStyle = new ExtendedStyleOriginal(uncovered, entry.ExtendedStyle.Bits & uncovered) };
            }
            else if (sameWindow.FirstOrDefault(e => e.Kind == entry.Kind) is { } existing)
            {
                return (existing, false);
            }

            var recorded = entry with { Sequence = _lastSequence + 1 };
            _entries.Add(recorded);
            try
            {
                Persist();
            }
            catch
            {
                _entries.Remove(recorded);
                throw;
            }

            _lastSequence = recorded.Sequence;
            return (recorded, true);
        }
    }

    /// <summary>Removes an entry (after it was reverted or found stale). Returns false if it was not present.</summary>
    public bool Remove(Guid id)
    {
        lock (_gate)
        {
            var index = _entries.FindIndex(e => e.Id == id);
            if (index < 0)
            {
                return false;
            }

            var removed = _entries[index];
            _entries.RemoveAt(index);
            try
            {
                Persist();
            }
            catch
            {
                _entries.Insert(index, removed);
                throw;
            }

            return true;
        }
    }

    private void Persist()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var document = new JournalDocument { Entries = _entries };
        var tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(document, JournalJsonContext.Journal.JournalDocument));
        File.Move(tempPath, FilePath, overwrite: true);
    }

    private static (List<JournalEntry> Entries, int Skipped) Parse(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("entries", out var entriesElement) ||
            entriesElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Journal root must be an object with an 'entries' array.");
        }

        // Entries are parsed one by one: a single damaged entry must not discard the others' recovery data.
        var entries = new List<JournalEntry>();
        var skipped = 0;
        foreach (var element in entriesElement.EnumerateArray())
        {
            try
            {
                var entry = element.Deserialize(JournalJsonContext.Journal.JournalEntry);
                if (entry is { IsWellFormed: true })
                {
                    entries.Add(entry);
                    continue;
                }
            }
            catch (JsonException)
            {
                // Counted as skipped below.
            }

            skipped++;
        }

        entries.Sort((a, b) => a.Sequence.CompareTo(b.Sequence));
        return (entries, skipped);
    }
}

/// <summary>On-disk journal document.</summary>
internal sealed class JournalDocument
{
    public int Version { get; set; } = 1;

    public List<JournalEntry> Entries { get; set; } = [];
}

/// <summary>Serializes <see cref="WindowIdentity"/> (HWNDs as 64-bit integers; System.Text.Json does not support nint).</summary>
internal sealed class WindowIdentityJsonConverter : JsonConverter<WindowIdentity>
{
    public override WindowIdentity Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected a window identity object.");
        }

        long handle = 0;
        uint processId = 0;
        long startTime = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            switch (name)
            {
                case "handle":
                    handle = reader.GetInt64();
                    break;
                case "processId":
                    processId = reader.GetUInt32();
                    break;
                case "processStartTime":
                    startTime = reader.GetInt64();
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        return new WindowIdentity((nint)handle, processId, startTime);
    }

    public override void Write(Utf8JsonWriter writer, WindowIdentity value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("handle", (long)value.Handle);
        writer.WriteNumber("processId", value.ProcessId);
        writer.WriteNumber("processStartTime", value.ProcessStartTime);
        writer.WriteEndObject();
    }
}

[JsonSerializable(typeof(JournalDocument))]
[JsonSerializable(typeof(JournalEntry))]
internal sealed partial class JournalJsonContext : JsonSerializerContext
{
    /// <summary>The context used for the journal file.</summary>
    public static JournalJsonContext Journal { get; } = new(new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    });
}

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Overpane.Core.Settings;

/// <summary>Outcome of <see cref="SettingsStore.Load"/>.</summary>
public enum SettingsLoadStatus
{
    /// <summary>The file existed and was read successfully.</summary>
    Loaded,

    /// <summary>No file existed; defaults were returned.</summary>
    CreatedDefaults,

    /// <summary>The file was unreadable; it was backed up and defaults were returned (SHELL-072).</summary>
    RecoveredFromCorruptFile,
}

/// <summary>Result of loading settings.</summary>
/// <param name="Settings">The settings to use.</param>
/// <param name="Status">What happened while loading.</param>
/// <param name="BackupPath">Where a corrupt file was copied, when <paramref name="Status"/> is <see cref="SettingsLoadStatus.RecoveredFromCorruptFile"/>.</param>
public sealed record SettingsLoadResult(OverpaneSettings Settings, SettingsLoadStatus Status, string? BackupPath = null);

/// <summary>
/// Reads and writes <see cref="OverpaneSettings"/> as JSON with atomic replacement (SHELL-072).
/// </summary>
/// <param name="filePath">Absolute path of the settings file.</param>
public sealed class SettingsStore(string filePath)
{
    /// <summary>Settings file name.</summary>
    public const string FileName = "settings.json";

    /// <summary>Absolute path of the settings file.</summary>
    public string FilePath { get; } = Path.GetFullPath(filePath);

    /// <summary>Default location: <c>%APPDATA%\OverpaneChatGlass\settings.json</c>.</summary>
    public static string DefaultFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Startup.AppPaths.AppFolderName, FileName);

    /// <summary>Loads settings, falling back to defaults when the file is missing or corrupt.</summary>
    public SettingsLoadResult Load()
    {
        if (!File.Exists(FilePath))
        {
            return new SettingsLoadResult(new OverpaneSettings(), SettingsLoadStatus.CreatedDefaults);
        }

        try
        {
            var json = File.ReadAllText(FilePath);
            var settings = JsonSerializer.Deserialize(json, SettingsJsonContext.Settings.OverpaneSettings)
                ?? throw new JsonException("Settings document is null.");
            settings.Normalize();
            return new SettingsLoadResult(settings, SettingsLoadStatus.Loaded);
        }
        catch (JsonException)
        {
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var backupPath = $"{FilePath}.corrupt-{stamp}";
            File.Copy(FilePath, backupPath, overwrite: true);
            return new SettingsLoadResult(new OverpaneSettings(), SettingsLoadStatus.RecoveredFromCorruptFile, backupPath);
        }
    }

    /// <summary>Writes settings atomically: serialize to a temp file, then replace the target.</summary>
    public void Save(OverpaneSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(directory);

        var tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, SettingsJsonContext.Settings.OverpaneSettings));
        File.Move(tempPath, FilePath, overwrite: true);
    }

    /// <summary>Deep copy via the same serialization used on disk.</summary>
    public static OverpaneSettings Clone(OverpaneSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var json = JsonSerializer.Serialize(settings, SettingsJsonContext.Settings.OverpaneSettings);
        return JsonSerializer.Deserialize(json, SettingsJsonContext.Settings.OverpaneSettings)!;
    }
}

[JsonSerializable(typeof(OverpaneSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext
{
    /// <summary>The context used for the settings file.</summary>
    public static SettingsJsonContext Settings { get; } = new(new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // A local file never embedded in HTML: keep hotkeys readable ("Alt + Q", not "Alt + Q").
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    });
}

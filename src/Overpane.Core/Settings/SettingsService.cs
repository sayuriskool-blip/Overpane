using Microsoft.Extensions.Logging;

namespace Overpane.Core.Settings;

/// <summary>Raised after settings change; both snapshots are immutable by convention.</summary>
public sealed class SettingsChangedEventArgs(OverpaneSettings previous, OverpaneSettings current) : EventArgs
{
    /// <summary>Settings before the change.</summary>
    public OverpaneSettings Previous { get; } = previous;

    /// <summary>Settings after the change.</summary>
    public OverpaneSettings Current { get; } = current;
}

/// <summary>
/// Owns the live settings (SHELL-072…074). <see cref="Current"/> is a snapshot that must be treated as read-only;
/// all changes go through <see cref="Update"/>, which persists them and notifies subscribers so they apply
/// immediately without a restart (SHELL-073).
/// </summary>
public sealed class SettingsService
{
    private readonly Lock _gate = new();
    private readonly SettingsStore _store;
    private readonly ILogger _logger;

    private SettingsService(SettingsStore store, ILogger logger, OverpaneSettings initial, SettingsLoadResult loadResult)
    {
        _store = store;
        _logger = logger;
        Current = initial;
        LoadResult = loadResult;
    }

    /// <summary>Raised after every successful <see cref="Update"/>.</summary>
    public event EventHandler<SettingsChangedEventArgs>? Changed;

    /// <summary>The current settings snapshot. Do not mutate; use <see cref="Update"/>.</summary>
    public OverpaneSettings Current { get; private set; }

    /// <summary>How the settings were obtained at startup (shown to the user when recovered from corruption).</summary>
    public SettingsLoadResult LoadResult { get; }

    /// <summary>Loads (and if needed migrates and saves) the settings.</summary>
    public static SettingsService Load(SettingsStore store, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(logger);

        var result = store.Load();
        var settings = result.Settings;
        var mustSave = result.Status != SettingsLoadStatus.Loaded;

        if (SettingsMigrator.Migrate(settings))
        {
            logger.LogInformation("Settings migrated to schema version {Version}", settings.Version);
            mustSave = true;
        }

        switch (result.Status)
        {
            case SettingsLoadStatus.RecoveredFromCorruptFile:
                logger.LogWarning("Settings file was corrupt; defaults restored, original backed up to {BackupPath}", result.BackupPath);
                break;
            case SettingsLoadStatus.CreatedDefaults:
                logger.LogInformation("No settings file found; created defaults at {Path}", store.FilePath);
                break;
        }

        var service = new SettingsService(store, logger, settings, result);
        if (mustSave)
        {
            service.TrySave(settings);
        }

        return service;
    }

    /// <summary>
    /// Applies <paramref name="mutate"/> to a copy of the current settings, normalizes, persists, swaps the snapshot,
    /// and raises <see cref="Changed"/>. The change applies in memory even if persisting fails (it is logged).
    /// </summary>
    public void Update(Action<OverpaneSettings> mutate)
    {
        ArgumentNullException.ThrowIfNull(mutate);

        SettingsChangedEventArgs args;
        lock (_gate)
        {
            var previous = Current;
            var next = SettingsStore.Clone(previous);
            mutate(next);
            next.Normalize();
            TrySave(next);
            Current = next;
            args = new SettingsChangedEventArgs(previous, next);
        }

        Changed?.Invoke(this, args);
    }

    private void TrySave(OverpaneSettings settings)
    {
        try
        {
            _store.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Failed to save settings to {Path}", _store.FilePath);
        }
    }
}

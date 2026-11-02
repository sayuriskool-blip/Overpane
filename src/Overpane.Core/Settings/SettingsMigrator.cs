namespace Overpane.Core.Settings;

/// <summary>Upgrades older settings documents to <see cref="OverpaneSettings.CurrentVersion"/> (SHELL-074).</summary>
public static class SettingsMigrator
{
    /// <summary>
    /// Migrates <paramref name="settings"/> in place. Returns true if anything changed (the caller then saves).
    /// Documents from a <em>newer</em> build are left untouched; their unknown fields survive via extension data.
    /// </summary>
    public static bool Migrate(OverpaneSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.Version >= OverpaneSettings.CurrentVersion)
        {
            return false;
        }

        // Add one block per schema bump, oldest first, e.g.:
        // if (settings.Version < 2) { /* transform */ settings.Version = 2; }

        settings.Version = OverpaneSettings.CurrentVersion;
        return true;
    }
}

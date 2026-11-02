using Microsoft.Extensions.Logging.Abstractions;
using Overpane.Core.Settings;

namespace Overpane.Core.Tests.Settings;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    private string SettingsPath => _dir.Combine("settings.json");

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void First_load_creates_the_file_with_defaults()
    {
        var service = SettingsService.Load(new SettingsStore(SettingsPath), NullLogger.Instance);

        Assert.Equal(SettingsLoadStatus.CreatedDefaults, service.LoadResult.Status);
        Assert.True(File.Exists(SettingsPath));
    }

    [Fact]
    public void Update_persists_swaps_snapshot_and_notifies_SHELL_073()
    {
        var service = SettingsService.Load(new SettingsStore(SettingsPath), NullLogger.Instance);
        var before = service.Current;
        SettingsChangedEventArgs? raised = null;
        service.Changed += (_, e) => raised = e;

        service.Update(s => s.Toolbar.HoverTimeMs = 750);

        Assert.NotNull(raised);
        Assert.Same(before, raised.Previous);
        Assert.Same(service.Current, raised.Current);
        Assert.Equal(500, before.Toolbar.HoverTimeMs); // previous snapshot is not mutated
        Assert.Equal(750, service.Current.Toolbar.HoverTimeMs);
        Assert.Equal(750, new SettingsStore(SettingsPath).Load().Settings.Toolbar.HoverTimeMs);
    }

    [Fact]
    public void Update_normalizes_out_of_range_values()
    {
        var service = SettingsService.Load(new SettingsStore(SettingsPath), NullLogger.Instance);

        service.Update(s => s.Glass.BlurLevel = 99);

        Assert.Equal(GlassSettings.MaxBlurLevel, service.Current.Glass.BlurLevel);
    }

    [Fact]
    public void Older_schema_is_migrated_and_saved_SHELL_074()
    {
        File.WriteAllText(SettingsPath, """{ "version": 0, "pip": { "autoMove": true } }""");

        var service = SettingsService.Load(new SettingsStore(SettingsPath), NullLogger.Instance);

        Assert.Equal(OverpaneSettings.CurrentVersion, service.Current.Version);
        Assert.True(service.Current.Pip.AutoMove);
        Assert.Contains($"\"version\": {OverpaneSettings.CurrentVersion}", File.ReadAllText(SettingsPath), StringComparison.Ordinal);
    }

    [Fact]
    public void Newer_schema_is_left_untouched()
    {
        var future = OverpaneSettings.CurrentVersion + 1;
        File.WriteAllText(SettingsPath, $$"""{ "version": {{future}}, "newThing": 1 }""");

        var service = SettingsService.Load(new SettingsStore(SettingsPath), NullLogger.Instance);

        Assert.Equal(future, service.Current.Version);
        Assert.Contains("newThing", File.ReadAllText(SettingsPath), StringComparison.Ordinal);
    }
}

using MemoryJar.Data;
using MemoryJar.Models;
using System.IO;
using MemoryJar.Animation;
using MemoryJar.Worlds;

namespace MemoryJar.Services;

public sealed class AppServices
{
    public string DataRoot { get; }
    public JsonFileStore Json { get; }
    public MemoryRepository Memories { get; }
    public TimeCapsuleRepository Capsules { get; }
    public WorldTimeService WorldTime { get; } = new();
    public AnimationClock AnimationClock { get; }
    public RuntimePerformanceProbe Performance { get; }
    public PhotoImageCache Photos { get; } = new();
    public AudioService Audio { get; } = new();
    public BackupService Backup { get; }
    public JarSharingService Sharing { get; }
    public AppSettings Settings { get; private set; } = new();
    public IReadOnlyList<Jar> Jars { get; private set; } = [];

    public AppServices(string? dataRoot = null, string? profileOutput = null, int profileWarmupSeconds = 0, int profileSampleSeconds = 0)
    {
        DataRoot = string.IsNullOrWhiteSpace(dataRoot)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoryJar")
            : Path.GetFullPath(dataRoot);
        Performance = new RuntimePerformanceProbe(profileOutput, profileWarmupSeconds, profileSampleSeconds);
        Json = new JsonFileStore(Performance);
        AnimationClock = new AnimationClock(Performance);
        Memories = new MemoryRepository(Json, DataRoot);
        Capsules = new TimeCapsuleRepository(Json, DataRoot);
        Backup = new BackupService(Json, DataRoot);
        Sharing = new JarSharingService(Json, DataRoot);
    }

    public async Task LoadAsync()
    {
        Memories.ClearCache();
        Capsules.ClearCache();
        Directory.CreateDirectory(DataRoot);

        Settings = await Json.LoadAsync<AppSettings>(
            Path.Combine(DataRoot, "settings.json"),
            IsValid
        ) ?? new AppSettings();
        NormalizeSettings(Settings);
        Audio.ApplySettings(Settings);

        var jarRoot = Path.Combine(DataRoot, "jars");

        Directory.CreateDirectory(jarRoot);

        var jars = new List<Jar>();

        foreach (var file in Directory.EnumerateFiles(
            jarRoot, "jar.json", SearchOption.AllDirectories))
        {
            var jar = await Json.LoadAsync<Jar>(
                file, IsValid);

            if (jar is not null)
                jars.Add(jar);
        }

        Jars = jars
            .OrderByDescending(j => j.UpdatedAtUtc)
            .ToList();
        await MigrateShelfPositionsAsync();
        await EnsureSpiritsAsync();
        var lastAutomaticBackup = Settings.LastAutomaticBackupUtc;
        await Backup.RunAutomaticIfDueAsync(Settings);
        if (Settings.LastAutomaticBackupUtc != lastAutomaticBackup) await SaveSettingsAsync();
    }
    public async Task<Jar> CreateJarAsync(string name, JarTheme theme = JarTheme.Sakura)
    {
        var occupied = Jars.Where(j => j.ShelfPage >= 0 && j.ShelfSlot >= 0).Select(j => (j.ShelfPage, j.ShelfSlot)).ToHashSet();
        var position = FindFirstShelfSlot(occupied);
        var jar = new Jar { Name = string.IsNullOrWhiteSpace(name) ? WorldThemeRegistry.Get(theme).DisplayName : name.Trim(), Theme = theme, ShelfPage = position.Page, ShelfSlot = position.Slot };
        jar.Spirit = MemorySpirit.CreateDefault(jar.Id, theme);
        await Json.SaveAtomicAsync(Path.Combine(DataRoot, "jars", jar.Id.ToString("N"), "jar.json"), jar);
        Jars = [jar, .. Jars]; return jar;
    }
    public void RegisterImportedJar(Jar jar) => Jars = [jar, .. Jars.Where(item => item.Id != jar.Id)];
    public Task UpdateJarAsync(Jar jar) => Json.SaveAtomicAsync(Path.Combine(DataRoot, "jars", jar.Id.ToString("N"), "jar.json"), jar);
    public async Task DeleteJarAsync(Jar jar)
    {
        var path = Path.Combine(DataRoot, "jars", jar.Id.ToString("N"));
        if (Directory.Exists(path)) await Task.Run(() => Directory.Delete(path, true));
        Jars = Jars.Where(item => item.Id != jar.Id).ToList();
    }
    public Task SaveSettingsAsync() => Json.SaveAtomicAsync(Path.Combine(DataRoot, "settings.json"), Settings);
    public Task ReloadAsync() => LoadAsync();
    public void RestoreDefaultSettings()
    {
        Settings = new AppSettings();
        NormalizeSettings(Settings);
        AnimationClock.TargetFps = Settings.TargetFps;
        Audio.ApplySettings(Settings);
    }
    private static void NormalizeSettings(AppSettings settings)
    {
        if (settings.TargetFps is not (15 or 30 or 60)) settings.TargetFps = 30;
        settings.MasterVolume = Math.Clamp(settings.MasterVolume, 0, 1);
        settings.MusicVolume = Math.Clamp(settings.MusicVolume, 0, 1);
        settings.AmbientVolume = Math.Clamp(settings.AmbientVolume, 0, 1);
        settings.EffectsVolume = Math.Clamp(settings.EffectsVolume, 0, 1);
    }
    private static bool IsValid<T>(T value) => value switch
    {
        Jar jar => jar.Id != Guid.Empty && !string.IsNullOrWhiteSpace(jar.Name) && jar.SchemaVersion <= SchemaVersions.Current,
        AppSettings settings => settings.SchemaVersion <= SchemaVersions.Current && settings.TargetFps is 15 or 30 or 60,
        _ => true
    };
    private async Task MigrateShelfPositionsAsync()
    {
        var occupied = new HashSet<(int Page, int Slot)>();
        foreach (var jar in Jars.OrderBy(j => j.CreatedAtUtc))
        {
            if (jar.ShelfPage < 0 || jar.ShelfSlot < 0 || occupied.Contains((jar.ShelfPage, jar.ShelfSlot)))
            {
                var position = FindFirstShelfSlot(occupied);
                jar.ShelfPage = position.Page; jar.ShelfSlot = position.Slot;
                await UpdateJarAsync(jar);
            }
            occupied.Add((jar.ShelfPage, jar.ShelfSlot));
        }
    }

    private async Task EnsureSpiritsAsync()
    {
        foreach (var jar in Jars)
        {
            if (jar.Spirit is not null && jar.Spirit.Id != Guid.Empty && jar.Spirit.JarId == jar.Id && jar.Spirit.SchemaVersion <= SchemaVersions.Current) continue;
            jar.Spirit = MemorySpirit.CreateDefault(jar.Id, jar.Theme);
            await UpdateJarAsync(jar);
        }
    }

    public async Task AwardMemoryCreatedAsync(Jar jar)
    {
        EnsureSpirit(jar);
        jar.Spirit!.MemoriesCelebrated++;
        AddBondExperience(jar.Spirit, 10);
        await UpdateJarAsync(jar);
    }

    public async Task<bool> InteractWithSpiritAsync(Jar jar)
    {
        EnsureSpirit(jar);
        var spirit = jar.Spirit!;
        if (spirit.LastInteractionAtUtc is { } last && DateTime.UtcNow - last < TimeSpan.FromSeconds(5)) return false;
        spirit.LastInteractionAtUtc = DateTime.UtcNow;
        spirit.InteractionCount++;
        AddBondExperience(spirit, 2);
        await UpdateJarAsync(jar);
        return true;
    }

    public async Task UpdateSpiritAsync(Jar jar, string name, SpiritPersonality personality)
    {
        EnsureSpirit(jar);
        var defaultName = MemorySpirit.CreateDefault(jar.Id, jar.Theme).Name;
        jar.Spirit!.Name = string.IsNullOrWhiteSpace(name) ? defaultName : name.Trim()[..Math.Min(32, name.Trim().Length)];
        jar.Spirit.Personality = personality;
        await UpdateJarAsync(jar);
    }

    public void DisposePhotoCache() => Photos.Dispose();

    private static void EnsureSpirit(Jar jar) => jar.Spirit ??= MemorySpirit.CreateDefault(jar.Id, jar.Theme);
    private static void AddBondExperience(MemorySpirit spirit, int amount)
    {
        spirit.BondExperience += amount;
        while (spirit.BondExperience >= spirit.BondExperienceForNextLevel)
        {
            spirit.BondExperience -= spirit.BondExperienceForNextLevel;
            spirit.BondLevel++;
        }
    }
    private static (int Page, int Slot) FindFirstShelfSlot(IEnumerable<(int Page, int Slot)> occupied)
    {
        var taken = occupied.ToHashSet();
        for (var page = 0; ; page++) for (var slot = 0; slot < ShelfLayout.SlotsPerPage; slot++) if (!taken.Contains((page, slot))) return (page, slot);
    }
}

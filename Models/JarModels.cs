using System.IO;

namespace MemoryJar.Models;

public enum JarTheme { Sakura, Galaxy, Ocean, Forest, Winter, Sky }
public enum MemoryEmotion
{
    Happiness,
    Love,
    Peace,
    Sadness,
    Hope,
    Gratitude,
    Neutral,
    // Names retained for JSON compatibility with the foundation model.
    Joy = Happiness,
    Calm = Peace,
    Wonder = Hope,
    Nostalgia = Sadness
}
public enum VisualObjectType { Firefly, Blossom, Pebble, Star, Ribbon, Lantern, CrystalDroplet, Seedling, PinkFlower, SakuraFlower, GoldenStar, SmallStone, LuminousStar, PinkNebulaCrystal, CrescentMoon, BlueCrystal, MiniaturePlanet, Meteorite, GoldenCoral, PinkPearl, GlowingJellyfish, BlueSeashell, CoralSeedling, GoldenPearl, SeaStone, Sunflower, WildRose, GlowingButterfly, Dewdrop, OakSeedling, GoldenMushroom, Acorn }
public enum SpiritSpecies { Rabbit, Cat, SeaTurtle, Fox }
public enum SpiritPersonality { Curious, Gentle, Playful, Sleepy }
public enum SpiritActivity { Idle, Walk, Swim, Hop, Blink, Sit, Rest, Sleep, Explore, Happy, Celebrate }
public enum WorldTimeMode { FollowLocal, Fixed, Disabled }
public enum WorldTimePeriod { Morning, Afternoon, Evening, Night }
public enum AutomaticBackupFrequency { Disabled, Daily, Weekly }

public sealed class TimeCapsule
{
    public int SchemaVersion { get; set; } = SchemaVersions.Current;
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JarId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? PhotoFileName { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UnlockDateLocal { get; set; } = DateTime.Today.AddDays(30);
    public DateTime? OpenedAtUtc { get; set; }
    public double WorldX { get; set; } = -1;
    public double WorldY { get; set; } = -1;
    public Guid? ConvertedMemoryId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsUnlocked => DateTime.Now.Date >= UnlockDateLocal.Date;
    [System.Text.Json.Serialization.JsonIgnore]
    public string AttachmentPath => PhotoFileName ?? string.Empty;
}

public sealed class MemorySpirit
{
    public int SchemaVersion { get; set; } = SchemaVersions.Current;
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JarId { get; set; }
    public string Name { get; set; } = "Mochi";
    public SpiritSpecies Species { get; set; } = SpiritSpecies.Rabbit;
    public SpiritPersonality Personality { get; set; } = SpiritPersonality.Gentle;
    public int BondExperience { get; set; }
    public int BondLevel { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int InteractionCount { get; set; }
    public int MemoriesCelebrated { get; set; }
    public DateTime? LastInteractionAtUtc { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int BondExperienceForNextLevel => BondLevel * 25;
    [System.Text.Json.Serialization.JsonIgnore]
    public SpiritActivity CurrentActivity { get; set; } = SpiritActivity.Idle;

    public static MemorySpirit CreateDefault(Guid jarId, JarTheme theme = JarTheme.Sakura)
    {
        var galaxy = theme == JarTheme.Galaxy;
        var ocean = theme == JarTheme.Ocean;
        var forest = theme == JarTheme.Forest;
        return new()
        {
            JarId = jarId,
            Name = galaxy ? "Luna" : ocean ? "Bubbles" : forest ? "Maple" : "Mochi",
            Species = galaxy ? SpiritSpecies.Cat : ocean ? SpiritSpecies.SeaTurtle : forest ? SpiritSpecies.Fox : SpiritSpecies.Rabbit
        };
    }
}

public sealed class Jar
{
    public int SchemaVersion { get; set; } = SchemaVersions.Current;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Sakura Garden";
    public JarTheme Theme { get; set; } = JarTheme.Sakura;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsFavorite { get; set; }
    public string? CoverImagePath { get; set; }
    public int ShelfPage { get; set; } = -1;
    public int ShelfSlot { get; set; } = -1;
    public MemorySpirit? Spirit { get; set; }
}

public sealed class Memory
{
    public int SchemaVersion { get; set; } = SchemaVersions.Current;
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JarId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime EventDate { get; set; } = DateTime.Today;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public MemoryEmotion Emotion { get; set; } = MemoryEmotion.Neutral;
    public List<string> Tags { get; set; } = [];
    public bool IsFavorite { get; set; }
    public bool ExcludeFromMemoryRain { get; set; }
    public string? ImageFileName { get; set; }
    public string? PhotoFileName { get; set; }
    public string? AudioFileName { get; set; }
    public VisualObjectType VisualObject { get; set; } = VisualObjectType.Firefly;
    public double WorldX { get; set; } = -1;
    public double WorldY { get; set; } = -1;
    public DateTime? LastResurfacedLocalDate { get; set; }
    public int ResurfaceCount { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? AttachmentPath => PhotoFileName ?? ImageFileName;
    [System.Text.Json.Serialization.JsonIgnore]
    public string TagsLabel => Tags.Count == 0 ? "No tags" : string.Join(", ", Tags);
}

public sealed class WorldState
{
    public int SchemaVersion { get; set; } = SchemaVersions.Current;
    public Guid JarId { get; set; }
    public DateTime LastOpenedAtUtc { get; set; } = DateTime.UtcNow;
    public int Experience { get; set; }
    public int UnlockedDecorationCount { get; set; }
    public string SpiritMood { get; set; } = "Peaceful";
    public List<string> UnlockedFeatures { get; set; } = [];
}

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = SchemaVersions.Current;
    public string Language { get; set; } = "en-US";
    public int TargetFps { get; set; } = 30;
    public bool EnableMemoryRain { get; set; } = true;
    public bool EnableAudio { get; set; } = true;
    public bool HasCompletedOnboarding { get; set; }
    public bool EnableAutomaticMemoryRain { get; set; } = true;
    public WorldTimeMode WorldTimeMode { get; set; } = WorldTimeMode.FollowLocal;
    public WorldTimePeriod FixedWorldTimePeriod { get; set; } = WorldTimePeriod.Afternoon;
    public bool ReducedMotion { get; set; }
    public double MasterVolume { get; set; } = 0.8;
    public double MusicVolume { get; set; } = 0.55;
    public double AmbientVolume { get; set; } = 0.45;
    public double EffectsVolume { get; set; } = 0.7;
    public bool GlobalMute { get; set; }
    public bool PauseAudioWhenMinimized { get; set; } = true;
    public bool AutomaticBackupsEnabled { get; set; }
    public AutomaticBackupFrequency AutomaticBackupFrequency { get; set; } = AutomaticBackupFrequency.Disabled;
    public int AutomaticBackupRetention { get; set; } = 7;
    public string BackupDestination { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoryJar", "backups");
    public DateTime? LastAutomaticBackupUtc { get; set; }
    public DateTime? LastMemoryRainLocalDate { get; set; }
}

public static class SchemaVersions { public const int Current = 1; }

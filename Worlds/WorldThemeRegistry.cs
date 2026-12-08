using MemoryJar.Models;

namespace MemoryJar.Worlds;

public sealed class WorldThemeDefinition
{
    public required JarTheme Theme { get; init; }
    public required string DisplayName { get; init; }
    public required string Description { get; init; }
    public required string EmptyStateMessage { get; init; }
    public required string ThumbnailPath { get; init; }
    public required WorldLayerDefinition Layers { get; init; }
    public required WorldPlacementDefinition Placement { get; init; }
    public required SpiritDefinition Spirit { get; init; }
    public required EnvironmentAnimationDefinition Environment { get; init; }
    public required CapsuleArtworkDefinition Capsules { get; init; }
    public required Dictionary<MemoryEmotion, MemoryObjectDefinition> MemoryObjects { get; init; }
    public required string AccentColor { get; init; }
    public required string SecondaryAccentColor { get; init; }
    public ThemeAudioDefinition? Audio { get; init; }

    public MemoryObjectDefinition ObjectFor(MemoryEmotion emotion) =>
        MemoryObjects.TryGetValue(emotion, out var value) ? value : MemoryObjects[MemoryEmotion.Neutral];

    public string ObjectDisplayNameFor(MemoryEmotion emotion) => ObjectFor(emotion).DisplayName;
}

public sealed record WorldLayerDefinition(
    string Back,
    string Ground,
    string? Midground,
    string? Foreground,
    string Reflections)
{
    public string? Atmosphere { get; init; }
    public string? Water { get; init; }
    public string? PondWater { get; init; }
    public bool ForegroundAfterObjects { get; init; }
    public double ReflectionOpacity { get; init; } = 1;
    public IReadOnlyDictionary<WorldTimePeriod, WorldPeriodLayerSet> Periods { get; init; } = new Dictionary<WorldTimePeriod, WorldPeriodLayerSet>();
}

public sealed record WorldPeriodLayerSet(
    string? Back,
    string? Ground,
    string? Water,
    string? PondWater,
    string? Midground,
    string? Foreground,
    string? Atmosphere,
    string? Reflections);

public sealed record WorldPlacementDefinition(
    IReadOnlyList<(double X, double Y)> GroundPoints,
    IReadOnlyList<(double X, double Y)> AirPoints,
    IReadOnlyList<(double X, double Y)> EdgePoints,
    double CollisionRadius)
{
    public IReadOnlyList<PlacementExclusion> Exclusions { get; init; } = [];
}

public sealed record PlacementExclusion(double X, double Y, double Width, double Height);

public sealed record SpiritDefinition(
    SpiritSpecies Species,
    string DefaultName,
    string BaseSheet,
    string ActionSheet,
    int FrameWidth,
    int FrameHeight,
    int FrameCount,
    int FramesPerSecond,
    double AnchorX,
    double AnchorY,
    IReadOnlyList<(double X, double Y)> WalkPoints)
{
    public bool Aquatic { get; init; }
    public double DisplayScale { get; init; } = 1;
    public IReadOnlyList<IReadOnlyList<int>> WalkGroups { get; init; } = [];
}

public sealed record EnvironmentAnimationDefinition(
    string? PrimarySheet,
    int FrameWidth,
    int FrameHeight,
    int FrameCount,
    int FramesPerSecond,
    string? SecondarySheet)
{
    public int SecondaryFrameWidth { get; init; } = FrameWidth;
    public int SecondaryFrameHeight { get; init; } = FrameHeight;
    public int SecondaryFrameCount { get; init; } = FrameCount;
    public int SecondaryFramesPerSecond { get; init; } = FramesPerSecond;
    public string? TertiarySheet { get; init; }
    public int TertiaryFrameWidth { get; init; } = FrameWidth;
    public int TertiaryFrameHeight { get; init; } = FrameHeight;
    public int TertiaryFrameCount { get; init; } = FrameCount;
    public int TertiaryFramesPerSecond { get; init; } = FramesPerSecond;
}

public sealed record CapsuleArtworkDefinition(
    string SealedPath,
    string OpenPath,
    double AnchorX,
    double AnchorY);

public sealed record ThemeAudioDefinition(string? BackgroundMusicPath, string? AmbientPath, string? SpiritSoundPath);

public sealed record MemoryObjectDefinition(
    string AssetPath,
    int Width,
    int Height,
    double AnchorX,
    double AnchorY,
    bool Airborne)
{
    public string DisplayName { get; init; } = "Memory object";
    public VisualObjectType ObjectType { get; init; } = VisualObjectType.Firefly;
    public bool EdgePlaced { get; init; }
    public double DisplayScale { get; init; } = 1;
}

public static class WorldThemeRegistry
{
    private static readonly WorldThemeDefinition Sakura = CreateSakura();
    private static readonly WorldThemeDefinition Galaxy = CreateGalaxy();
    private static readonly WorldThemeDefinition Ocean = CreateOcean();
    private static readonly WorldThemeDefinition Forest = CreateForest();

    public static IReadOnlyList<WorldThemeDefinition> Supported { get; } = [Sakura, Galaxy, Ocean, Forest];

    public static WorldThemeDefinition Get(JarTheme theme) => theme switch
    {
        JarTheme.Galaxy => Galaxy,
        JarTheme.Ocean => Ocean,
        JarTheme.Forest => Forest,
        _ => Sakura
    };

    private static WorldThemeDefinition CreateSakura()
    {
        var ground = new[] { (.15, .72), (.25, .80), (.36, .70), (.46, .82), (.57, .72), (.68, .84), (.79, .70), (.88, .82) };
        var air = new[] { (.18, .34), (.31, .46), (.45, .29), (.58, .43), (.72, .32), (.84, .48), (.91, .27) };
        var edge = new[] { (.55, .68), (.64, .67), (.74, .69), (.84, .72), (.61, .78), (.78, .80) };
        return new WorldThemeDefinition
        {
            Theme = JarTheme.Sakura,
            DisplayName = "Sakura Garden",
            Description = "A moonlit garden with blossoms, water and a gentle rabbit.",
            EmptyStateMessage = "This garden is waiting for its first memory.",
            ThumbnailPath = "Worlds/Sakura/Jar/jar_thumbnail.png",
            Layers = new("Worlds/Sakura/World/world_back.png", "Worlds/Sakura/World/world_ground.png", "Worlds/Sakura/World/sakura_tree.png", null, "Worlds/Sakura/World/glass_reflections.png")
            {
                PondWater = "Worlds/Sakura/World/pond_water.png",
                Periods = CreatePeriodLayers("Sakura")
            },
            Placement = new(ground, air, edge, .095),
            Spirit = new(SpiritSpecies.Rabbit, "Mochi", "Characters/rabbit_sheet.png", "Characters/rabbit_spirit_actions_sheet.png", 192, 192, 8, 6, .50, .88, new[] { (.30, .735), (.38, .735), (.46, .735), (.54, .735) }) { WalkGroups = [new[] { 0, 1, 2, 3 }] },
            Environment = new("Effects/petals_sheet.png", 128, 128, 8, 10, "Effects/fireflies_sheet.png"),
            Capsules = new("Worlds/Sakura/Objects/time_capsule_sealed.png", "Worlds/Sakura/Objects/time_capsule_open.png", .50, .92),
            MemoryObjects = new()
            {
                [MemoryEmotion.Happiness] = new("Effects/petals_sheet.png", 128, 128, .50, .50, false) { DisplayName = "Sakura flower", ObjectType = VisualObjectType.SakuraFlower },
                [MemoryEmotion.Love] = new("Effects/petals_sheet.png", 128, 128, .50, .50, false) { DisplayName = "Pink flower", ObjectType = VisualObjectType.PinkFlower },
                [MemoryEmotion.Peace] = new("Effects/fireflies_sheet.png", 64, 64, .50, .50, true) { DisplayName = "Firefly", ObjectType = VisualObjectType.Firefly },
                [MemoryEmotion.Sadness] = new("Memories/Sakura/crystal_droplet.png", 96, 96, .50, .72, false) { DisplayName = "Crystal droplet", ObjectType = VisualObjectType.CrystalDroplet, EdgePlaced = true },
                [MemoryEmotion.Hope] = new("Memories/Sakura/seedling.png", 128, 128, .50, .90, false) { DisplayName = "Seedling", ObjectType = VisualObjectType.Seedling },
                [MemoryEmotion.Gratitude] = new("Memories/Sakura/golden_star.png", 96, 96, .50, .50, true) { DisplayName = "Golden star", ObjectType = VisualObjectType.GoldenStar },
                [MemoryEmotion.Neutral] = new("Memories/Sakura/small_stone.png", 96, 96, .50, .88, false) { DisplayName = "Small stone", ObjectType = VisualObjectType.SmallStone }
            },
            AccentColor = "#F2C77D",
            SecondaryAccentColor = "#E7A0A5"
            ,Audio = new("Audio/Sakura/background.mp3", "Audio/Sakura/ambience.wav", "Audio/Sakura/spirit_rabbit.wav")
        };
    }

    private static WorldThemeDefinition CreateGalaxy()
    {
        var ground = new[] { (.20, .74), (.34, .79), (.49, .72), (.64, .81), (.79, .73), (.88, .82) };
        var air = new[] { (.16, .25), (.30, .39), (.45, .22), (.59, .34), (.74, .24), (.88, .42) };
        var edge = new[] { (.27, .68), (.43, .67), (.61, .70), (.78, .68) };
        return new WorldThemeDefinition
        {
            Theme = JarTheme.Galaxy,
            DisplayName = "Galaxy World",
            Description = "A quiet cosmic diorama of nebulae, islands and distant stars.",
            EmptyStateMessage = "This constellation is waiting for its first memory.",
            ThumbnailPath = "Worlds/Galaxy/Jar/jar_thumbnail.png",
            Layers = new("Worlds/Galaxy/World/world_back.png", "Worlds/Galaxy/World/world_islands.png", "Worlds/Galaxy/World/nebula.png", "Worlds/Galaxy/World/crystals.png", "Worlds/Galaxy/World/glass_reflections.png")
            {
                Periods = CreatePeriodLayers("Galaxy")
            },
            Placement = new(ground, air, edge, .095),
            // These four points are on the broad lower-middle floating island. Keeping
            // them in one connected group prevents Luna from crossing the nebula gaps.
            Spirit = new(SpiritSpecies.Cat, "Luna", "Characters/cat_sheet.png", "Characters/cat_spirit_actions_sheet.png", 192, 192, 8, 6, .50, .88, new[] { (.46, .82), (.55, .82), (.64, .82), (.73, .82) }) { WalkGroups = [new[] { 0, 1, 2, 3 }] },
            Environment = new("Effects/Galaxy/stars_sheet.png", 128, 128, 8, 6, "Effects/Galaxy/shooting_stars_sheet.png")
            {
                SecondaryFrameWidth = 128,
                SecondaryFrameHeight = 128,
                SecondaryFrameCount = 12,
                SecondaryFramesPerSecond = 8
            },
            Capsules = new("Worlds/Galaxy/Objects/time_capsule_sealed.png", "Worlds/Galaxy/Objects/time_capsule_open.png", .50, .92),
            MemoryObjects = new()
            {
                [MemoryEmotion.Happiness] = new("Memories/Galaxy/luminous_star.png", 96, 96, .50, .50, true) { DisplayName = "Luminous star", ObjectType = VisualObjectType.LuminousStar },
                [MemoryEmotion.Love] = new("Memories/Galaxy/pink_nebula_crystal.png", 128, 128, .50, .88, false) { DisplayName = "Pink nebula crystal", ObjectType = VisualObjectType.PinkNebulaCrystal },
                [MemoryEmotion.Peace] = new("Memories/Galaxy/crescent_moon.png", 96, 96, .50, .50, true) { DisplayName = "Crescent moon", ObjectType = VisualObjectType.CrescentMoon },
                [MemoryEmotion.Sadness] = new("Memories/Galaxy/blue_crystal.png", 96, 96, .50, .88, false) { DisplayName = "Blue crystal", ObjectType = VisualObjectType.BlueCrystal },
                [MemoryEmotion.Hope] = new("Memories/Galaxy/miniature_planet.png", 128, 128, .50, .88, false) { DisplayName = "Miniature planet", ObjectType = VisualObjectType.MiniaturePlanet },
                [MemoryEmotion.Gratitude] = new("Memories/Galaxy/golden_star.png", 96, 96, .50, .50, true) { DisplayName = "Golden star", ObjectType = VisualObjectType.GoldenStar },
                [MemoryEmotion.Neutral] = new("Memories/Galaxy/meteorite.png", 96, 96, .50, .88, false) { DisplayName = "Meteorite", ObjectType = VisualObjectType.Meteorite }
            },
            AccentColor = "#B7A1FF",
            SecondaryAccentColor = "#6EC8FF"
            ,Audio = new("Audio/Galaxy/background.mp3", "Audio/Galaxy/ambience.wav", "Audio/Galaxy/spirit_cat.wav")
        };
    }

    private static WorldThemeDefinition CreateOcean()
    {
        var ground = new[] { (.16, .76), (.29, .82), (.43, .75), (.57, .84), (.70, .77), (.84, .83) };
        var air = new[] { (.16, .28), (.30, .46), (.45, .34), (.59, .55), (.74, .39), (.88, .27) };
        var edge = new[] { (.22, .68), (.38, .70), (.56, .67), (.74, .71), (.86, .69) };
        return new WorldThemeDefinition
        {
            Theme = JarTheme.Ocean,
            DisplayName = "Ocean Jar",
            Description = "A turquoise underwater haven with coral, bubbles and gentle tides.",
            EmptyStateMessage = "These waters are waiting for their first memory.",
            ThumbnailPath = "Worlds/Ocean/Jar/jar_thumbnail.png",
            Layers = new("Worlds/Ocean/World/world_back.png", "Worlds/Ocean/World/seabed.png", "Worlds/Ocean/World/coral_reef.png", "Worlds/Ocean/World/foreground_decorations.png", "Worlds/Ocean/World/glass_reflections.png")
            {
                Atmosphere = "Worlds/Ocean/World/underwater_light_rays.png",
                ForegroundAfterObjects = true,
                ReflectionOpacity = 1,
                Periods = CreatePeriodLayers("Ocean")
            },
            Placement = new(ground, air, edge, .095),
            Spirit = new(SpiritSpecies.SeaTurtle, "Bubbles", "Characters/turtle_sheet.png", "Characters/turtle_spirit_actions_sheet.png", 192, 192, 8, 6, .50, .88, new[] { (.24, .76), (.38, .78), (.54, .76), (.70, .80), (.84, .77) }) { Aquatic = true, DisplayScale = 1.35, WalkGroups = [new[] { 0, 1, 2, 3, 4 }] },
            Environment = new("Effects/Ocean/bubbles_sheet.png", 96, 96, 8, 8, "Effects/Ocean/fish_sheet.png")
            {
                SecondaryFrameWidth = 192,
                SecondaryFrameHeight = 128,
                SecondaryFrameCount = 8,
                SecondaryFramesPerSecond = 6,
                TertiarySheet = "Effects/Ocean/jellyfish_sheet.png",
                TertiaryFrameWidth = 128,
                TertiaryFrameHeight = 128,
                TertiaryFrameCount = 6,
                TertiaryFramesPerSecond = 5
            },
            Capsules = new("Worlds/Ocean/Objects/time_capsule_sealed.png", "Worlds/Ocean/Objects/time_capsule_open.png", .50, .92),
            MemoryObjects = new()
            {
                [MemoryEmotion.Happiness] = new("Memories/Ocean/golden_coral.png", 128, 128, .50, .88, false) { DisplayName = "Golden coral", ObjectType = VisualObjectType.GoldenCoral, DisplayScale = 1.35 },
                [MemoryEmotion.Love] = new("Memories/Ocean/pink_pearl.png", 96, 96, .50, .88, false) { DisplayName = "Pink pearl", ObjectType = VisualObjectType.PinkPearl, DisplayScale = 1.45 },
                [MemoryEmotion.Peace] = new("Memories/Ocean/glowing_jellyfish.png", 96, 96, .50, .50, true) { DisplayName = "Glowing jellyfish", ObjectType = VisualObjectType.GlowingJellyfish, DisplayScale = 1.45 },
                [MemoryEmotion.Sadness] = new("Memories/Ocean/blue_seashell.png", 96, 96, .50, .88, false) { DisplayName = "Blue seashell", ObjectType = VisualObjectType.BlueSeashell, DisplayScale = 1.45 },
                [MemoryEmotion.Hope] = new("Memories/Ocean/coral_seedling.png", 128, 128, .50, .88, false) { DisplayName = "Coral seedling", ObjectType = VisualObjectType.CoralSeedling, DisplayScale = 1.35 },
                [MemoryEmotion.Gratitude] = new("Memories/Ocean/golden_pearl.png", 96, 96, .50, .50, true) { DisplayName = "Golden pearl", ObjectType = VisualObjectType.GoldenPearl, DisplayScale = 1.45 },
                [MemoryEmotion.Neutral] = new("Memories/Ocean/sea_stone.png", 96, 96, .50, .88, false) { DisplayName = "Sea stone", ObjectType = VisualObjectType.SeaStone, DisplayScale = 1.45 }
            },
            AccentColor = "#72E0D2",
            SecondaryAccentColor = "#5DA9E9"
            ,Audio = new("Audio/Ocean/background.mp3", "Audio/Ocean/ambience.wav", "Audio/Ocean/spirit_turtle.wav")
        };
    }

    private static WorldThemeDefinition CreateForest()
    {
        var ground = new[] { (.14, .80), (.27, .84), (.36, .76), (.84, .78), (.92, .84), (.96, .88) };
        var air = new[] { (.17, .30), (.31, .48), (.45, .25), (.59, .42), (.74, .34), (.87, .52) };
        var edge = new[] { (.14, .70), (.30, .70), (.84, .69), (.94, .72) };
        return new WorldThemeDefinition
        {
            Theme = JarTheme.Forest,
            DisplayName = "Enchanted Forest",
            Description = "An amber woodland of moss, streams, mushrooms and gentle sunlight.",
            EmptyStateMessage = "This woodland is waiting for its first memory.",
            ThumbnailPath = "Worlds/Forest/Jar/jar_thumbnail.png",
            Layers = new("Worlds/Forest/World/world_back.png", "Worlds/Forest/World/ground.png", "Worlds/Forest/World/ancient_trees.png", "Worlds/Forest/World/foreground_vegetation.png", "Worlds/Forest/World/glass_reflections.png")
            {
                Atmosphere = "Worlds/Forest/World/sunlight_overlay.png",
                Water = "Worlds/Forest/World/waterfall_stream.png",
                ForegroundAfterObjects = true,
                Periods = CreatePeriodLayers("Forest")
            },
            Placement = new WorldPlacementDefinition(ground, air, edge, .095)
            {
                Exclusions =
                [
                    new(.43, .34, .30, .38), // ancient tree trunk and houses
                    new(.58, .68, .25, .25), // waterfall and central stream
                    new(.34, .78, .43, .15)  // lower stream channel
                ]
            },
            Spirit = new(SpiritSpecies.Fox, "Maple", "Characters/fox_sheet.png", "Characters/fox_spirit_actions_sheet.png", 192, 192, 8, 6, .50, .88, new[] { (.17, .79), (.27, .82), (.84, .78), (.92, .83) }) { WalkGroups = [new[] { 0, 1 }, new[] { 2, 3 }] },
            Environment = new("Effects/Forest/leaves_sheet.png", 128, 128, 8, 10, "Effects/Forest/butterflies_sheet.png")
            {
                SecondaryFrameWidth = 128,
                SecondaryFrameHeight = 96,
                SecondaryFrameCount = 6,
                SecondaryFramesPerSecond = 6,
                TertiarySheet = "Effects/Forest/fireflies_sheet.png",
                TertiaryFrameWidth = 64,
                TertiaryFrameHeight = 64,
                TertiaryFrameCount = 6,
                TertiaryFramesPerSecond = 8
            },
            Capsules = new("Worlds/Forest/Objects/time_capsule_sealed.png", "Worlds/Forest/Objects/time_capsule_open.png", .50, .92),
            MemoryObjects = new()
            {
                [MemoryEmotion.Happiness] = new("Memories/Forest/sunflower.png", 128, 128, .50, .88, false) { DisplayName = "Sunflower", ObjectType = VisualObjectType.Sunflower },
                [MemoryEmotion.Love] = new("Memories/Forest/wild_rose.png", 96, 96, .50, .88, false) { DisplayName = "Wild rose", ObjectType = VisualObjectType.WildRose },
                [MemoryEmotion.Peace] = new("Memories/Forest/glowing_butterfly.png", 96, 96, .50, .50, true) { DisplayName = "Glowing butterfly", ObjectType = VisualObjectType.GlowingButterfly },
                [MemoryEmotion.Sadness] = new("Memories/Forest/dewdrop.png", 96, 96, .50, .72, false) { DisplayName = "Dewdrop", ObjectType = VisualObjectType.Dewdrop, EdgePlaced = true },
                [MemoryEmotion.Hope] = new("Memories/Forest/oak_seedling.png", 128, 128, .50, .88, false) { DisplayName = "Oak seedling", ObjectType = VisualObjectType.OakSeedling },
                [MemoryEmotion.Gratitude] = new("Memories/Forest/golden_mushroom.png", 96, 96, .50, .88, false) { DisplayName = "Golden mushroom", ObjectType = VisualObjectType.GoldenMushroom },
                [MemoryEmotion.Neutral] = new("Memories/Forest/acorn.png", 96, 96, .50, .88, false) { DisplayName = "Acorn", ObjectType = VisualObjectType.Acorn }
            },
            AccentColor = "#D6A65D",
            SecondaryAccentColor = "#86B66A"
            ,Audio = new("Audio/Forest/background.mp3", "Audio/Forest/ambience.wav", "Audio/Forest/spirit_fox.wav")
        };
    }

    private static IReadOnlyDictionary<WorldTimePeriod, WorldPeriodLayerSet> CreatePeriodLayers(string theme)
    {
        return Enum.GetValues<WorldTimePeriod>().ToDictionary(
            period => period,
            period =>
            {
                var name = period.ToString();
                var root = $"Worlds/{theme}/World/Periods/{name}";
                return new WorldPeriodLayerSet(
                    $"Worlds/{theme}/World/world_back_{name.ToLowerInvariant()}.png",
                    $"{root}/ground.png",
                    $"{root}/water.png",
                    $"{root}/pond_water.png",
                    $"{root}/midground.png",
                    $"{root}/foreground.png",
                    $"{root}/atmosphere.png",
                    $"{root}/reflections.png");
            });
    }
}

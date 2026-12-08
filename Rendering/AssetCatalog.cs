namespace MemoryJar.Rendering;

public static class AssetCatalog
{
    public const string RoomBackWall = "Worlds/Sakura/Room/room_back_wall.png";
    public const string RoomShelves = "Worlds/Sakura/Room/room_shelves.png";
    public const string RoomLampGlow = "Worlds/Sakura/Room/room_lamp_glow.png";
    public const string LanternGlowSheet = "Worlds/Sakura/Room/lantern_glow_sheet.png";
    public const string JarGlass = "Jar/jar_glass_front.png";
    public const string SakuraWorldBack = "Worlds/Sakura/World/world_back.png";
    public const string SakuraWorldGround = "Worlds/Sakura/World/world_ground.png";
    public const string SakuraTree = "Worlds/Sakura/World/sakura_tree.png";
    public const string SakuraPond = "Worlds/Sakura/World/pond_water.png";
    public const string PondRipplesSheet = "Worlds/Sakura/World/pond_ripples_sheet.png";
    public const string SakuraReflections = "Worlds/Sakura/World/glass_reflections.png";
    public const string PetalSheet = "Effects/petals_sheet.png";
    public const string FireflySheet = "Effects/fireflies_sheet.png";
    public const string RabbitSheet = "Characters/rabbit_sheet.png";
    public const string RabbitSpiritActionsSheet = "Characters/rabbit_spirit_actions_sheet.png";
    public const string CrystalDroplet = "Memories/Sakura/crystal_droplet.png";
    public const string Seedling = "Memories/Sakura/seedling.png";
    public const string GoldenStar = "Memories/Sakura/golden_star.png";
    public const string SmallStone = "Memories/Sakura/small_stone.png";
    public const string TimeCapsuleSealed = "Worlds/Sakura/Objects/time_capsule_sealed.png";
    public const string TimeCapsuleOpen = "Worlds/Sakura/Objects/time_capsule_open.png";
    public const string MemoryRainGlow = "Effects/memory_rain_glow.png";
    public const string SakuraMorningOverlay = "Worlds/Sakura/World/morning_overlay.png";
    public const string SakuraAfternoonOverlay = "Worlds/Sakura/World/afternoon_overlay.png";
    public const string SakuraEveningOverlay = "Worlds/Sakura/World/evening_overlay.png";
    public const string SakuraNightOverlay = "Worlds/Sakura/World/night_overlay.png";
}

public sealed record SpriteSheetDefinition(string AssetPath, int FrameWidth, int FrameHeight, int FrameCount, int FramesPerSecond);

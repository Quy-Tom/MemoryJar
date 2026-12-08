namespace MemoryJar.Services;

public static class ShelfLayout
{
    public const int SlotsPerPage = 4;
    // These are artwork-space coordinates from the supplied composite room.
    // The first two jars rest on the left work shelf; the last two rest on the
    // lower right shelf. Positions remain normalized so Viewbox scaling and
    // existing persisted page/slot assignments are unaffected.
    public const double JarThumbnailWidth = 150d;
    public const double JarThumbnailHeightPixels = 168d;
    public const double JarThumbnailHeight = JarThumbnailHeightPixels / 900d;
    public const double JarContainerWidth = 170d;
    private static readonly ShelfSlot[] Slots =
    [
        new(0.255, 550d / 900d),
        new(0.400, 550d / 900d),
        new(0.600, 635d / 900d),
        new(0.755, 635d / 900d)
    ];
    public static ShelfSlot SlotFor(int slot) => Slots[Math.Clamp(slot, 0, SlotsPerPage - 1)];
    public static (double X, double Y) PositionFor(int slot)
    {
        var shelf = SlotFor(slot);
        // ShelfSlot.CenterX is the artwork-space center. ItemsControl positions
        // the transparent button by its top-left, so center the 170px hit area
        // without changing the persisted page/slot identity.
        return (shelf.CenterX - (JarContainerWidth / 2d) / 1600d, shelf.BaselineY - JarThumbnailHeight);
    }
}

public readonly record struct ShelfSlot(double CenterX, double BaselineY);

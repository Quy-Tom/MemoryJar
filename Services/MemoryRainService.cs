using MemoryJar.Models;

namespace MemoryJar.Services;

public sealed class MemoryRainService
{
    public Memory? SelectCandidate(IEnumerable<Memory> memories, AppSettings settings, DateTime localDate, bool automatic)
    {
        if (automatic && (!settings.EnableAutomaticMemoryRain || settings.LastMemoryRainLocalDate?.Date == localDate.Date)) return null;
        var eligible = memories
            .Where(memory => !memory.ExcludeFromMemoryRain &&
                             (!automatic || memory.EventDate.Date < localDate.Date) &&
                             memory.LastResurfacedLocalDate?.Date != localDate.Date)
            .OrderBy(memory => memory.ResurfaceCount)
            .ThenBy(memory => memory.LastResurfacedLocalDate ?? DateTime.MinValue)
            .ThenBy(memory => memory.EventDate)
            .ToList();
        return eligible.FirstOrDefault();
    }
}

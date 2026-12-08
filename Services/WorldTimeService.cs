using MemoryJar.Models;

namespace MemoryJar.Services;

public interface ILocalTimeProvider
{
    DateTime NowLocal { get; }
}

public sealed class SystemLocalTimeProvider : ILocalTimeProvider
{
    public DateTime NowLocal => DateTime.Now;
}

public sealed class WorldTimeService(ILocalTimeProvider? timeProvider = null)
{
    private readonly ILocalTimeProvider _time = timeProvider ?? new SystemLocalTimeProvider();

    public WorldTimePeriod GetPeriod(AppSettings settings) => settings.WorldTimeMode switch
    {
        WorldTimeMode.Disabled => WorldTimePeriod.Night,
        WorldTimeMode.Fixed => settings.FixedWorldTimePeriod,
        _ => GetPeriod(_time.NowLocal)
    };

    public static WorldTimePeriod GetPeriod(DateTime localTime) => localTime.Hour switch
    {
        >= 5 and < 11 => WorldTimePeriod.Morning,
        >= 11 and < 17 => WorldTimePeriod.Afternoon,
        >= 17 and < 20 => WorldTimePeriod.Evening,
        _ => WorldTimePeriod.Night
    };
}

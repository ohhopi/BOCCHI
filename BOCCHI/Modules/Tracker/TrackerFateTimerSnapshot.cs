namespace BOCCHI.Modules.Tracker;

public class TrackerFateTimerSnapshot
{
    public long LastSpawnAtUnix { get; set; } = 0;

    public long LastPopAtUnix { get; set; } = 0;

    public double AverageRespawnSeconds { get; set; } = 0;

    public int RespawnSampleCount { get; set; } = 0;
}

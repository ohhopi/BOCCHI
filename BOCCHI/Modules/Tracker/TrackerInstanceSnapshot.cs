using System.Collections.Generic;

namespace BOCCHI.Modules.Tracker;

public class TrackerInstanceSnapshot
{
    public Dictionary<uint, TrackerFateTimerSnapshot> FateTimers { get; set; } = new();

    public Dictionary<uint, TrackerCriticalEncounterTimerSnapshot> CriticalEncounterTimers { get; set; } = new();

    public string? InstanceKey { get; set; }

    public long UpdatedAtUnix { get; set; }
}

using System.Collections.Generic;

namespace BOCCHI.Modules.Tracker;

public readonly record struct TrackerCriticalEncounterDefinition(uint Id, string SpawnedBy, int? TriggerLevel, int RespawnMinutes);

public static class TrackerCriticalEncounterDefinitions
{
    public static IReadOnlyList<TrackerCriticalEncounterDefinition> All { get; } =
    [
        new(37, "Crescent Inkstain", 20, 60),
        new(40, string.Empty, null, 120),
        new(36, string.Empty, null, 120),
        new(45, string.Empty, null, 120),
        new(46, string.Empty, null, 120),
        new(47, string.Empty, null, 120),
        new(39, "Crescent Byblos", 13, 60),
        new(44, "Crescent Garula", 1, 60),
        new(42, "Crescent Fan", 5, 60),
        new(33, "Crescent Monk", 15, 60),
        new(41, "Crescent Petalodite", 7, 60),
        new(34, string.Empty, null, 120),
        new(35, string.Empty, null, 120),
        new(38, string.Empty, null, 120),
        new(43, string.Empty, null, 120),
        new(48, string.Empty, null, 0),
    ];
}

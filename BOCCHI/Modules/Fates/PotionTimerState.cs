using System;
using System.Collections.Generic;

namespace BOCCHI.Modules.Fates;

public class PotionTimerState
{
    public Dictionary<uint, DateTimeOffset> NextSpawns { get; } = [];

    public Dictionary<uint, PotionTimerSource> Sources { get; } = [];

    public long UpdatedAtUnix { get; set; } = 0;

    public string? InstanceKey { get; set; }
}

using System;
using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.Tracker;

public class TrackerConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.enabled")]
    public bool Enabled { get; set; } = true;

    [IntRange(1, 30)]
    public int ObjectStaleSeconds { get; set; } = 3;

    public int EffectiveObjectStaleSeconds
    {
        get => Math.Clamp(ObjectStaleSeconds, 1, 30);
    }
}

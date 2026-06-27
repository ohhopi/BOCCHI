using System;
using System.Numerics;

namespace BOCCHI.Modules.Tracker;

public class TrackerActiveObjectEntry
{
    public ulong ObjectKey { get; set; }

    public string Label { get; set; } = string.Empty;

    public Vector3 Position { get; set; } = Vector3.Zero;

    public DateTimeOffset FirstSeenAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LastSeenAt { get; set; } = DateTimeOffset.UtcNow;
}

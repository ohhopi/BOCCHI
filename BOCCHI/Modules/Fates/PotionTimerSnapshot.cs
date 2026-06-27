namespace BOCCHI.Modules.Fates;

public class PotionTimerSnapshot
{
    public long? PersistentNextSpawnUnix { get; set; }

    public long? PleadingNextSpawnUnix { get; set; }

    public PotionTimerSource PersistentSource { get; set; } = PotionTimerSource.Unknown;

    public PotionTimerSource PleadingSource { get; set; } = PotionTimerSource.Unknown;

    public long UpdatedAtUnix { get; set; }

    public string? InstanceKey { get; set; }
}

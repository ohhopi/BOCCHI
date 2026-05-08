using System;

namespace BOCCHI.Modules.Fates;

public class PotionTimerStore(Config pluginConfig)
{
    public void Load(PotionTimerState state)
    {
        var snapshot = pluginConfig.PotionTimers;
        if (snapshot == null)
        {
            return;
        }

        if (snapshot.PersistentNextSpawnUnix.HasValue)
        {
            state.NextSpawns[PotionTimerIds.PersistentPotsFateId] = DateTimeOffset.FromUnixTimeSeconds(snapshot.PersistentNextSpawnUnix.Value);
            state.Sources[PotionTimerIds.PersistentPotsFateId] = snapshot.PersistentSource;
        }

        if (snapshot.PleadingNextSpawnUnix.HasValue)
        {
            state.NextSpawns[PotionTimerIds.PleadingPotsFateId] = DateTimeOffset.FromUnixTimeSeconds(snapshot.PleadingNextSpawnUnix.Value);
            state.Sources[PotionTimerIds.PleadingPotsFateId] = snapshot.PleadingSource;
        }

        state.UpdatedAtUnix = snapshot.UpdatedAtUnix;
    }

    public void Save(PotionTimerState state)
    {
        pluginConfig.PotionTimers = new PotionTimerSnapshot
        {
            PersistentNextSpawnUnix = state.NextSpawns.TryGetValue(PotionTimerIds.PersistentPotsFateId, out var persistent)
                ? persistent.ToUnixTimeSeconds()
                : null,
            PleadingNextSpawnUnix = state.NextSpawns.TryGetValue(PotionTimerIds.PleadingPotsFateId, out var pleading)
                ? pleading.ToUnixTimeSeconds()
                : null,
            PersistentSource = state.Sources.TryGetValue(PotionTimerIds.PersistentPotsFateId, out var persistentSource)
                ? persistentSource
                : PotionTimerSource.Unknown,
            PleadingSource = state.Sources.TryGetValue(PotionTimerIds.PleadingPotsFateId, out var pleadingSource)
                ? pleadingSource
                : PotionTimerSource.Unknown,
            UpdatedAtUnix = state.UpdatedAtUnix,
        };
        pluginConfig.Save();
    }
}

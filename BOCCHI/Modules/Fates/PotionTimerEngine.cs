using System;

namespace BOCCHI.Modules.Fates;

public class PotionTimerEngine
{
    public bool TryGetPrediction(PotionTimerState state, uint fateId, DateTimeOffset now, out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source)
    {
        eta = TimeSpan.Zero;
        spawnAt = default;
        source = PotionTimerSource.Unknown;

        if (!state.NextSpawns.TryGetValue(fateId, out spawnAt))
        {
            return false;
        }

        while (spawnAt <= now)
        {
            spawnAt = spawnAt.AddMinutes(60);
        }

        eta = spawnAt - now;
        source = state.Sources.TryGetValue(fateId, out var existingSource) ? existingSource : PotionTimerSource.Unknown;
        return true;
    }

    public bool TryGetSpawnAt(PotionTimerState state, uint fateId, out DateTimeOffset spawnAt)
    {
        return state.NextSpawns.TryGetValue(fateId, out spawnAt);
    }

    public void ApplyManual(PotionTimerState state, int minutesUntilSpawn, DateTimeOffset now)
    {
        var spawnAt = now.AddMinutes(minutesUntilSpawn);
        state.NextSpawns[PotionTimerIds.PersistentPotsFateId] = spawnAt;
        state.NextSpawns[PotionTimerIds.PleadingPotsFateId] = spawnAt;
        state.Sources[PotionTimerIds.PersistentPotsFateId] = PotionTimerSource.Manual;
        state.Sources[PotionTimerIds.PleadingPotsFateId] = PotionTimerSource.Manual;
        state.UpdatedAtUnix = now.ToUnixTimeSeconds();
    }

    public void RecordObservedSpawn(PotionTimerState state, uint fateId, DateTimeOffset now)
    {
        var otherFateId = PotionTimerIds.GetOtherPotionFateId(fateId);
        state.NextSpawns[fateId] = now.AddMinutes(60);
        state.NextSpawns[otherFateId] = now.AddMinutes(30);
        state.Sources[fateId] = PotionTimerSource.Observed;
        state.Sources[otherFateId] = PotionTimerSource.Observed;
        state.UpdatedAtUnix = now.ToUnixTimeSeconds();
    }
}

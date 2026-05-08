using System;

namespace BOCCHI.Modules.Fates;

public interface IPotionTimerReader
{
    bool TryGetPersistentPotsPrediction(out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source);

    bool TryGetPleadingPotsPrediction(out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source);

    bool TryGetPotionPrediction(uint fateId, out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source);

    bool TryGetPotionSpawnAt(uint fateId, out DateTimeOffset spawnAt);
}

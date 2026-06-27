using System;
using System.Collections.Generic;
using System.Linq;

namespace BOCCHI.Modules.Fates;

public class PotionTimerService(
    PotionTimerEngine engine,
    PotionTimerStore store,
    Func<string?> instanceKeyProvider
) : IPotionTimerReader, IPotionTimerWriter
{
    private readonly PotionTimerState state = new();

    private readonly Dictionary<uint, bool> lastPotionFateActive = [];

    private bool hasLoadedSnapshot = false;

    public void Tick()
    {
        EnsureLoaded();
    }

    public void ObserveActiveFates(IEnumerable<uint> activeFateIds)
    {
        EnsureLoaded();

        var activeSet = activeFateIds.ToHashSet();
        var hasChanged = false;
        foreach (var fateId in PotionTimerIds.All)
        {
            var isActive = activeSet.Contains(fateId);
            lastPotionFateActive.TryGetValue(fateId, out var wasActive);

            if (isActive && !wasActive)
            {
                engine.RecordObservedSpawn(state, fateId, DateTimeOffset.UtcNow);
                hasChanged = true;
            }

            lastPotionFateActive[fateId] = isActive;
        }

        if (hasChanged)
        {
            store.Save(state);
        }
    }

    public void ApplyManual(int minutesUntilSpawn, uint nextFateId)
    {
        EnsureLoaded();
        engine.ApplyManual(state, minutesUntilSpawn, nextFateId, DateTimeOffset.UtcNow);
        store.Save(state);
    }

    public void Refresh()
    {
        ResetState();
        hasLoadedSnapshot = false;
    }

    public bool TryGetPersistentPotsPrediction(out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source)
    {
        EnsureLoaded();
        return engine.TryGetPrediction(state, PotionTimerIds.PersistentPotsFateId, DateTimeOffset.UtcNow, out eta, out spawnAt, out source);
    }

    public bool TryGetPleadingPotsPrediction(out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source)
    {
        EnsureLoaded();
        return engine.TryGetPrediction(state, PotionTimerIds.PleadingPotsFateId, DateTimeOffset.UtcNow, out eta, out spawnAt, out source);
    }

    public bool TryGetPotionPrediction(uint fateId, out TimeSpan eta, out DateTimeOffset spawnAt, out PotionTimerSource source)
    {
        EnsureLoaded();
        return engine.TryGetPrediction(state, fateId, DateTimeOffset.UtcNow, out eta, out spawnAt, out source);
    }

    public bool TryGetPotionSpawnAt(uint fateId, out DateTimeOffset spawnAt)
    {
        EnsureLoaded();
        return engine.TryGetSpawnAt(state, fateId, out spawnAt);
    }

    private void EnsureLoaded()
    {
        var currentKey = instanceKeyProvider();

        if (hasLoadedSnapshot && state.InstanceKey == currentKey)
        {
            return;
        }

        ResetState();
        state.InstanceKey = currentKey;
        store.Load(state, currentKey, DateTimeOffset.UtcNow);
        hasLoadedSnapshot = true;
    }

    private void ResetState()
    {
        lastPotionFateActive.Clear();
        state.NextSpawns.Clear();
        state.Sources.Clear();
        state.UpdatedAtUnix = 0;
        state.InstanceKey = null;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using BOCCHI.Modules.Automator;

namespace BOCCHI.Modules.Fates;

public class PotionTimerService(PotionTimerEngine engine, PotionTimerStore store, FatesConfig fatesConfig, AutomatorConfig automatorConfig) : IPotionTimerReader, IPotionTimerWriter
{
    private readonly PotionTimerState state = new();

    private readonly Dictionary<uint, bool> lastPotionFateActive = [];

    private bool hasLoadedSnapshot = false;

    private bool hasAppliedManualPotionSeed = false;

    private (bool useSeed, int minutesUntilSpawn, int applyVersion)? lastManualPotionSeedConfig = null;

    public void Tick()
    {
        EnsureLoaded();
        ApplyManualPotionSeed();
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

    public void Refresh()
    {
        hasAppliedManualPotionSeed = false;
        lastManualPotionSeedConfig = null;
        lastPotionFateActive.Clear();
        state.NextSpawns.Clear();
        state.Sources.Clear();
        state.UpdatedAtUnix = 0;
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
        if (hasLoadedSnapshot)
        {
            return;
        }

        store.Load(state);
        hasLoadedSnapshot = true;
    }

    private void ApplyManualPotionSeed()
    {
        if (!fatesConfig.UseManualPotionTimer || !automatorConfig.ShouldPrioritizePotionFates)
        {
            return;
        }

        var config = (
            useSeed: true,
            minutesUntilSpawn: fatesConfig.EffectiveAppliedManualMinutesUntilNextPotionSpawn,
            applyVersion: fatesConfig.ManualPotionTimerApplyVersion
        );

        if (hasAppliedManualPotionSeed && lastManualPotionSeedConfig == config)
        {
            return;
        }

        engine.ApplyManual(state, config.minutesUntilSpawn, DateTimeOffset.UtcNow);
        hasAppliedManualPotionSeed = true;
        lastManualPotionSeedConfig = config;
        store.Save(state);
    }
}

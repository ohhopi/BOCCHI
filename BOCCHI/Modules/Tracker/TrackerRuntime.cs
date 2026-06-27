using System;
using System.Collections.Generic;
using System.Linq;
using BOCCHI.Data;
using BOCCHI.Enums;
using BOCCHI.Modules.StateManager;
using Dalamud.Game.ClientState.Fates;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using LuminaTreasure = Lumina.Excel.Sheets.Treasure;

namespace BOCCHI.Modules.Tracker;

public class TrackerRuntime(Config pluginConfig, Func<string?> instanceKeyProvider)
{
    private const float ObjectDespawnConfirmDistance = 120f;

    private static readonly TimeSpan SnapshotSaveDebounce = TimeSpan.FromSeconds(5);

    private readonly Dictionary<ulong, TrackerActiveObjectEntry> activeChests = [];

    private readonly Dictionary<ulong, TrackerActiveObjectEntry> activeCarrots = [];

    private readonly Dictionary<uint, bool> lastFateActive = [];

    private readonly Dictionary<uint, DynamicEventState> lastCriticalEncounterStates = [];

    private readonly Dictionary<uint, DateTimeOffset> criticalEncounterRegisterDetectedAt = [];

    private readonly HashSet<uint> criticalEncountersSeenThisInstance = [];

    private readonly Dictionary<uint, EventProgress> fateProgress = [];

    private readonly Dictionary<uint, EventProgress> criticalEncounterProgress = [];

    private readonly Dictionary<uint, string> chestLabelsByBaseId = [];

    private readonly Dictionary<uint, TrackerCriticalEncounterDefinition> criticalEncounterDefinitionsById = TrackerCriticalEncounterDefinitions.All.ToDictionary(definition => definition.Id, definition => definition);

    private readonly Dictionary<uint, DynamicEvent> criticalEncounters = [];

    private TrackerInstanceSnapshot snapshot = new();

    private bool snapshotLoaded = false;

    private bool snapshotDirty = false;

    private DateTimeOffset lastSnapshotSaveAt = DateTimeOffset.MinValue;

    public IReadOnlyCollection<TrackerActiveObjectEntry> ActiveChests
    {
        get => activeChests.Values;
    }

    public IReadOnlyCollection<TrackerActiveObjectEntry> ActiveCarrots
    {
        get => activeCarrots.Values;
    }

    public IReadOnlyDictionary<uint, EventProgress> FateProgress
    {
        get => fateProgress;
    }

    public IReadOnlyDictionary<uint, EventProgress> CriticalEncounterProgress
    {
        get => criticalEncounterProgress;
    }

    public IReadOnlyDictionary<uint, DynamicEvent> CriticalEncounters
    {
        get => criticalEncounters;
    }

    public void Tick()
    {
        EnsureSnapshotLoaded();

        UpdateActiveChestLog();
        UpdateActiveCarrotLog();

        var activeFates = Svc.Fates
            .Where(fate => EventData.Fates.ContainsKey((uint)fate.FateId))
            .ToDictionary(fate => (uint)fate.FateId, fate => fate);

        UpdateFateProgress(activeFates);
        UpdateFateTimers(activeFates.Keys);

        UpdateCriticalEncounters();

        FlushSnapshotIfDue();
    }

    public void Refresh()
    {
        activeCarrots.Clear();
        activeChests.Clear();
        lastFateActive.Clear();
        lastCriticalEncounterStates.Clear();
        criticalEncounterRegisterDetectedAt.Clear();
        criticalEncountersSeenThisInstance.Clear();
        fateProgress.Clear();
        criticalEncounterProgress.Clear();
        criticalEncounters.Clear();
        snapshotLoaded = false;
        snapshotDirty = false;
    }

    public bool TryGetCriticalEncounterUntilStart(uint criticalEncounterId, out TimeSpan untilStart)
    {
        untilStart = TimeSpan.Zero;

        if (!criticalEncounters.TryGetValue(criticalEncounterId, out var encounter) || encounter.State != DynamicEventState.Register)
        {
            return false;
        }

        if (!criticalEncounterRegisterDetectedAt.TryGetValue(criticalEncounterId, out var detectedAt))
        {
            return false;
        }

        var remaining = TimeSpan.FromMinutes(3) - (DateTimeOffset.UtcNow - detectedAt);
        untilStart = remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        return true;
    }

    public bool HasSeenCriticalEncounter(uint criticalEncounterId)
    {
        return criticalEncountersSeenThisInstance.Contains(criticalEncounterId);
    }

    public bool TryGetCriticalEncounterDefinition(uint criticalEncounterId, out TrackerCriticalEncounterDefinition definition)
    {
        return criticalEncounterDefinitionsById.TryGetValue(criticalEncounterId, out definition);
    }

    public bool TryGetFateCompletionEta(uint fateId, out TimeSpan eta)
    {
        eta = TimeSpan.Zero;

        if (!fateProgress.TryGetValue(fateId, out var progress))
        {
            return false;
        }

        var estimate = progress.EstimateTimeToCompletion();
        if (estimate == null)
        {
            return false;
        }

        eta = estimate.Value;
        return true;
    }

    public bool TryGetCriticalEncounterCompletionEta(uint criticalEncounterId, out TimeSpan eta)
    {
        eta = TimeSpan.Zero;

        if (!criticalEncounterProgress.TryGetValue(criticalEncounterId, out var progress))
        {
            return false;
        }

        var estimate = progress.EstimateTimeToCompletion();
        if (estimate == null)
        {
            return false;
        }

        eta = estimate.Value;
        return true;
    }

    public bool TryGetFateLastPop(uint fateId, out DateTimeOffset lastPopAt)
    {
        EnsureSnapshotLoaded();

        lastPopAt = default;
        if (!snapshot.FateTimers.TryGetValue(fateId, out var timer))
        {
            return false;
        }

        if (timer.LastPopAtUnix <= 0)
        {
            return false;
        }

        lastPopAt = DateTimeOffset.FromUnixTimeSeconds(timer.LastPopAtUnix);
        return true;
    }

    public bool TryGetFateRespawn(uint fateId, out TimeSpan respawn)
    {
        EnsureSnapshotLoaded();

        respawn = TimeSpan.Zero;
        if (!snapshot.FateTimers.TryGetValue(fateId, out var timer))
        {
            return false;
        }

        if (timer.AverageRespawnSeconds <= 0)
        {
            return false;
        }

        respawn = TimeSpan.FromSeconds(timer.AverageRespawnSeconds);
        return true;
    }

    public bool TryGetFateNextSpawn(uint fateId, out TimeSpan eta, out DateTimeOffset nextSpawnAt)
    {
        eta = TimeSpan.Zero;
        nextSpawnAt = default;

        if (!TryGetFateLastPop(fateId, out var lastPopAt) || !TryGetFateRespawn(fateId, out var respawn))
        {
            return false;
        }

        nextSpawnAt = lastPopAt.Add(respawn);
        eta = nextSpawnAt - DateTimeOffset.UtcNow;
        if (eta < TimeSpan.Zero)
        {
            eta = TimeSpan.Zero;
        }

        return true;
    }

    public bool TryGetCriticalEncounterLastPop(uint criticalEncounterId, out DateTimeOffset lastPopAt)
    {
        EnsureSnapshotLoaded();

        lastPopAt = default;
        if (!snapshot.CriticalEncounterTimers.TryGetValue(criticalEncounterId, out var timer))
        {
            return false;
        }

        if (timer.LastPopAtUnix <= 0)
        {
            return false;
        }

        lastPopAt = DateTimeOffset.FromUnixTimeSeconds(timer.LastPopAtUnix);
        return true;
    }

    public bool TryGetCriticalEncounterNextSpawn(uint criticalEncounterId, out TimeSpan eta, out DateTimeOffset nextSpawnAt)
    {
        eta = TimeSpan.Zero;
        nextSpawnAt = default;

        if (!criticalEncounterDefinitionsById.TryGetValue(criticalEncounterId, out var definition) || definition.RespawnMinutes <= 0 || !TryGetCriticalEncounterLastPop(criticalEncounterId, out var lastPopAt))
        {
            return false;
        }

        nextSpawnAt = lastPopAt.AddMinutes(definition.RespawnMinutes);
        eta = nextSpawnAt - DateTimeOffset.UtcNow;
        if (eta < TimeSpan.Zero)
        {
            eta = TimeSpan.Zero;
        }

        return true;
    }

    public void ResetCriticalEncounter(uint criticalEncounterId)
    {
        EnsureSnapshotLoaded();

        GetOrCreateCriticalEncounterTimer(criticalEncounterId).LastPopAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        SaveSnapshot();
    }

    public void ResetAllCriticalEncounters()
    {
        EnsureSnapshotLoaded();

        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var definition in TrackerCriticalEncounterDefinitions.All)
        {
            GetOrCreateCriticalEncounterTimer(definition.Id).LastPopAtUnix = nowUnix;
        }

        SaveSnapshot();
    }

    private void EnsureSnapshotLoaded()
    {
        var currentKey = instanceKeyProvider();

        if (snapshotLoaded && snapshot.InstanceKey == currentKey)
        {
            return;
        }

        var loaded = pluginConfig.TrackerSnapshot ?? new TrackerInstanceSnapshot();
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var keyMismatch = loaded.InstanceKey == null || currentKey == null || loaded.InstanceKey != currentKey;
        var ttlExpired = loaded.UpdatedAtUnix == 0 || nowUnix - loaded.UpdatedAtUnix > StateManagerModule.PersistedStateTtlSeconds;

        if (keyMismatch || ttlExpired)
        {
            foreach (var timer in loaded.FateTimers.Values)
            {
                timer.LastSpawnAtUnix = 0;
                timer.LastPopAtUnix = 0;
            }

            loaded.CriticalEncounterTimers.Clear();
            loaded.InstanceKey = currentKey;
            loaded.UpdatedAtUnix = 0;
        }

        snapshot = loaded;
        if (pluginConfig.TrackerSnapshot == null)
        {
            pluginConfig.TrackerSnapshot = snapshot;
        }

        snapshotLoaded = true;
    }

    private void SaveSnapshot()
    {
        var currentKey = instanceKeyProvider();
        if (currentKey == null)
        {
            return;
        }

        snapshot.InstanceKey = currentKey;
        snapshot.UpdatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        pluginConfig.TrackerSnapshot = snapshot;
        pluginConfig.Save();
        snapshotDirty = false;
        lastSnapshotSaveAt = DateTimeOffset.UtcNow;
    }

    private void MarkSnapshotDirty()
    {
        snapshotDirty = true;
    }

    private void FlushSnapshotIfDue()
    {
        if (!snapshotDirty)
        {
            return;
        }

        if (DateTimeOffset.UtcNow - lastSnapshotSaveAt < SnapshotSaveDebounce)
        {
            return;
        }

        SaveSnapshot();
    }

    private void UpdateFateTimers(IEnumerable<uint> activeFates)
    {
        var active = activeFates.ToHashSet();
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var hasChanges = false;

        foreach (var fateId in EventData.Fates.Keys)
        {
            var isActive = active.Contains(fateId);
            if (!lastFateActive.TryGetValue(fateId, out var wasActive))
            {
                lastFateActive[fateId] = isActive;

                if (isActive)
                {
                    GetOrCreateFateTimer(fateId).LastSpawnAtUnix = nowUnix;
                    hasChanges = true;
                }

                continue;
            }

            if (!wasActive && isActive)
            {
                var timer = GetOrCreateFateTimer(fateId);

                if (timer.LastPopAtUnix > 0)
                {
                    var observedRespawnSeconds = nowUnix - timer.LastPopAtUnix;
                    if (observedRespawnSeconds > 0 && observedRespawnSeconds <= 21600)
                    {
                        if (timer.RespawnSampleCount <= 0)
                        {
                            timer.AverageRespawnSeconds = observedRespawnSeconds;
                            timer.RespawnSampleCount = 1;
                        }
                        else
                        {
                            var weightedTotal = timer.AverageRespawnSeconds * timer.RespawnSampleCount;
                            timer.RespawnSampleCount++;
                            timer.AverageRespawnSeconds = (weightedTotal + observedRespawnSeconds) / timer.RespawnSampleCount;
                        }
                    }
                }

                timer.LastSpawnAtUnix = nowUnix;
                hasChanges = true;
            }

            if (wasActive && !isActive)
            {
                GetOrCreateFateTimer(fateId).LastPopAtUnix = nowUnix;
                hasChanges = true;
            }

            lastFateActive[fateId] = isActive;
        }

        if (hasChanges)
        {
            MarkSnapshotDirty();
        }
    }

    private void UpdateFateProgress(IReadOnlyDictionary<uint, IFate> activeFates)
    {
        var staleIds = fateProgress.Keys.Where(id => !activeFates.ContainsKey(id)).ToList();
        foreach (var id in staleIds)
        {
            fateProgress.Remove(id);
        }

        foreach (var (fateId, fate) in activeFates)
        {
            if (fate.Progress <= 0)
            {
                continue;
            }

            if (!fateProgress.TryGetValue(fateId, out var progress))
            {
                progress = new EventProgress();
                fateProgress[fateId] = progress;
            }

            if (progress.Count == 0 || progress.Latest != fate.Progress)
            {
                progress.Add(fate.Progress);
            }

            if (fate.Progress >= 100)
            {
                fateProgress.Remove(fateId);
            }
        }
    }

    private unsafe void UpdateCriticalEncounters()
    {
        criticalEncounters.Clear();

        var instance = PublicContentOccultCrescent.GetInstance();
        if (instance != null)
        {
            foreach (var encounter in instance->DynamicEventContainer.Events.ToArray())
            {
                var criticalEncounterId = (uint)encounter.DynamicEventId;
                if (!criticalEncounterDefinitionsById.ContainsKey(criticalEncounterId))
                {
                    continue;
                }

                criticalEncounters[criticalEncounterId] = encounter;
            }
        }

        UpdateCriticalEncounterProgress();
        UpdateCriticalEncounterTimers();
    }

    private void UpdateCriticalEncounterTimers()
    {
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var now = DateTimeOffset.UtcNow;
        var hasChanges = false;

        foreach (var definition in TrackerCriticalEncounterDefinitions.All)
        {
            var currentState = criticalEncounters.TryGetValue(definition.Id, out var encounter)
                ? encounter.State
                : DynamicEventState.Inactive;

            if (!lastCriticalEncounterStates.TryGetValue(definition.Id, out var previousState))
            {
                previousState = DynamicEventState.Inactive;
            }

            if (previousState != DynamicEventState.Register && currentState == DynamicEventState.Register)
            {
                GetOrCreateCriticalEncounterTimer(definition.Id).LastPopAtUnix = nowUnix;
                criticalEncounterRegisterDetectedAt[definition.Id] = now;
                criticalEncountersSeenThisInstance.Add(definition.Id);
                hasChanges = true;
            }
            else if (currentState != DynamicEventState.Register)
            {
                criticalEncounterRegisterDetectedAt.Remove(definition.Id);
            }

            if (currentState != DynamicEventState.Inactive)
            {
                criticalEncountersSeenThisInstance.Add(definition.Id);
            }

            lastCriticalEncounterStates[definition.Id] = currentState;
        }

        if (hasChanges)
        {
            MarkSnapshotDirty();
        }
    }

    private void UpdateCriticalEncounterProgress()
    {
        var staleIds = criticalEncounterProgress.Keys.Where(id => !criticalEncounters.TryGetValue(id, out var encounter) || encounter.State != DynamicEventState.Battle).ToList();
        foreach (var id in staleIds)
        {
            criticalEncounterProgress.Remove(id);
        }

        foreach (var encounter in criticalEncounters.Values)
        {
            if (encounter.State != DynamicEventState.Battle || encounter.Progress <= 0)
            {
                continue;
            }

            var criticalEncounterId = (uint)encounter.DynamicEventId;
            if (!criticalEncounterProgress.TryGetValue(criticalEncounterId, out var progress))
            {
                progress = new EventProgress();
                criticalEncounterProgress[criticalEncounterId] = progress;
            }

            if (progress.Count == 0 || progress.Latest != encounter.Progress)
            {
                progress.Add(encounter.Progress);
            }

            if (encounter.Progress >= 100)
            {
                criticalEncounterProgress.Remove(criticalEncounterId);
            }
        }
    }

    private void UpdateActiveChestLog()
    {
        EnsureChestTypeMap();

        var chests = Svc.Objects
            .Where(obj => obj is { ObjectKind: ObjectKind.Treasure, IsDead: false, IsTargetable: true } && obj.IsValid());

        UpdateObjectLog(activeChests, chests, obj => GetChestLabel(obj.BaseId));
    }

    private void UpdateActiveCarrotLog()
    {
        var carrots = Svc.Objects
            .Where(obj => obj is { ObjectKind: ObjectKind.EventObj, BaseId: (uint)OccultObjectType.Carrot, IsDead: false } && obj.IsValid());

        UpdateObjectLog(activeCarrots, carrots, _ => "panel.carrots.label");
    }

    private void UpdateObjectLog(Dictionary<ulong, TrackerActiveObjectEntry> target, IEnumerable<IGameObject> objects, Func<IGameObject, string> labelSelector)
    {
        var now = DateTimeOffset.UtcNow;
        var seen = new HashSet<ulong>();

        foreach (var obj in objects)
        {
            var key = GetObjectKey(obj);
            seen.Add(key);

            if (!target.TryGetValue(key, out var entry))
            {
                target[key] = new TrackerActiveObjectEntry
                {
                    ObjectKey = key,
                    Label = labelSelector(obj),
                    Position = obj.Position,
                    FirstSeenAt = now,
                    LastSeenAt = now,
                };

                continue;
            }

            entry.Label = labelSelector(obj);
            entry.Position = obj.Position;
            entry.LastSeenAt = now;
        }

        var staleFor = TimeSpan.FromSeconds(pluginConfig.TrackerConfig.EffectiveObjectStaleSeconds);
        var staleKeys = target
            .Where(kv => !seen.Contains(kv.Key) && now - kv.Value.LastSeenAt >= staleFor && IsPlayerNearPosition(kv.Value.Position))
            .Select(kv => kv.Key)
            .ToList();

        foreach (var staleKey in staleKeys)
        {
            target.Remove(staleKey);
        }
    }

    private void EnsureChestTypeMap()
    {
        if (chestLabelsByBaseId.Count > 0)
        {
            return;
        }

        var treasureSheet = Svc.Data.GetExcelSheet<LuminaTreasure>();
        if (treasureSheet == null)
        {
            return;
        }

        foreach (var row in treasureSheet)
        {
            var label = row.SGB.RowId switch
            {
                1596 => "panel.chests.types.bronze",
                1597 => "panel.chests.types.silver",
                _ => string.Empty,
            };

            if (label == string.Empty)
            {
                continue;
            }

            chestLabelsByBaseId[(uint)row.RowId] = label;
        }
    }

    private string GetChestLabel(uint baseId)
    {
        if (chestLabelsByBaseId.TryGetValue(baseId, out var label))
        {
            return label;
        }

        return "panel.chests.types.unknown";
    }

    private static ulong GetObjectKey(IGameObject gameObject)
    {
        if (gameObject.GameObjectId != 0)
        {
            return gameObject.GameObjectId;
        }

        return unchecked((ulong)gameObject.Address);
    }

    private static bool IsPlayerNearPosition(System.Numerics.Vector3 position)
    {
        if (!Player.Available)
        {
            return false;
        }

        return System.Numerics.Vector3.Distance(Player.Position, position) <= ObjectDespawnConfirmDistance;
    }

    private TrackerFateTimerSnapshot GetOrCreateFateTimer(uint fateId)
    {
        if (!snapshot.FateTimers.TryGetValue(fateId, out var timer))
        {
            timer = new TrackerFateTimerSnapshot();
            snapshot.FateTimers[fateId] = timer;
        }

        return timer;
    }

    private TrackerCriticalEncounterTimerSnapshot GetOrCreateCriticalEncounterTimer(uint criticalEncounterId)
    {
        if (!snapshot.CriticalEncounterTimers.TryGetValue(criticalEncounterId, out var timer))
        {
            timer = new TrackerCriticalEncounterTimerSnapshot();
            snapshot.CriticalEncounterTimers[criticalEncounterId] = timer;
        }

        return timer;
    }
}

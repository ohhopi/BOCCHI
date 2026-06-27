using System;
using System.Linq;
using System.Numerics;
using BOCCHI.Chains;
using BOCCHI.Data;
using BOCCHI.Enums;
using BOCCHI.Modules.CriticalEncounters;
using BOCCHI.Modules.Fates;
using BOCCHI.Modules.StateManager;
using BOCCHI.Modules.Teleporter;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using Ocelot.Chain;
using Ocelot.IPC;

namespace BOCCHI.Modules.Automator;

public class Automator
{
    private static bool IsChainActive
    {
        get => ChainManager.Queues.Count > 0;
    }

    public Activity? Activity { get; private set; } = null;

    public bool IsPotionPrepositionWindowActive { get; private set; } = false;

    public uint? PotionPrepositionTargetFateId { get; private set; } = null;

    private bool wasPotionPrepositionWindowActive = false;

    private int idleTime = 0;

    public void PostUpdate(AutomatorModule module, IFramework framework)
    {
        var vnav = module.GetIPCSubscriber<VNavmesh>();
        var lifestream = module.GetIPCSubscriber<Lifestream>();
        if (!vnav.IsReady() || !lifestream.IsReady())
        {
            return;
        }

        // Snapshot last frame's window state. The InFate resume block uses this to avoid re-attaching
        // a non-pot fate mid-preposition, and the preposition block uses it to abort only on entry.
        var wasActive = wasPotionPrepositionWindowActive;
        try
        {
            var states = module.GetModule<StateManagerModule>();
            if (Activity == null)
            {
                if (states.GetState() == State.InCombat)
                {
                    return;
                }

                if (states.GetState() == State.InCriticalEncounter)
                {
                    var critical = module.GetModule<CriticalEncountersModule>();

                    // State.InCriticalEncounter can linger after a CE ends (CurrentEventId clears later than encounter states),
                    // so all entries may be Inactive here. Resume only when there's a real live encounter to attach to.
                    DynamicEvent? live = null;
                    foreach (var ev in critical.CriticalEncounters.Values)
                    {
                        if (ev.State != DynamicEventState.Inactive)
                        {
                            live = ev;
                        }
                    }

                    if (live is { } encounter && EventData.CriticalEncounters.TryGetValue(encounter.DynamicEventId, out var data))
                    {
                        Activity = new CriticalEncounter(data, lifestream, vnav, module, critical);
                        module.Debug($"Resuming running activity: {Activity.GetName()}");
                    }

                    return;
                }

                if (states.GetState() == State.InFate)
                {
                    Activity ??= module.Config.ShouldPrioritizePotionFates ? FindPotionFate(module, lifestream, vnav) : null;

                    // While the preposition window is active, don't re-attach to a non-pot fate — that
                    // caused per-frame oscillation with the abort below, flickering the Automator panel
                    // and tearing down the travel chain each frame.
                    if (!wasActive)
                    {
                        Activity ??= FindFate(module, lifestream, vnav, ignorePotionFates: false);
                    }

                    if (Activity != null)
                    {
                        module.Debug($"Resuming running activity: {Activity.GetName()}");
                        return;
                    }

                    if (!wasActive)
                    {
                        return;
                    }
                    // wasActive && Activity == null: fall through so the preposition block can refresh
                    // the window state and keep the travel chain moving.
                }
            }

            if (Activity != null && !Activity.IsValid())
            {
                AbortCurrentActivity(vnav);
            }

            // Switch to a currently-active pot fate if one appears mid-activity (pot priority)
            var activePotionFate = module.Config.ShouldPrioritizePotionFates ? FindPotionFate(module, lifestream, vnav) : null;
            IsPotionPrepositionWindowActive = false;
            PotionPrepositionTargetFateId = null;

            if (activePotionFate != null && states.GetState() != State.InCriticalEncounter && (Activity == null || Activity.data.Id != activePotionFate.data.Id))
            {
                AbortCurrentActivity(vnav);
                Activity = activePotionFate;
                module.Debug($"Prioritized active potion fate: {Activity.GetName()}");
            }

            // Pre-position for an upcoming pot fate spawn
            if (activePotionFate == null
                && states.GetState() != State.InCriticalEncounter
                && ShouldPrepositionForPotionFate(module, out var targetPotionFate))
            {
                IsPotionPrepositionWindowActive = true;
                PotionPrepositionTargetFateId = targetPotionFate.Id;

                // Abort only on transition into the window; otherwise the InFate resume re-attach would
                // get torn down every frame.
                if (!wasActive && Activity != null && !PotionTimerIds.IsPotionFate(Activity.data.Id))
                {
                    module.Debug($"Entering potion pre-position window for {targetPotionFate.InternalName}");
                    AbortCurrentActivity(vnav);
                }

                if (IsChainActive)
                {
                    return;
                }

                // Skip resubmit while vnav is still pathing — chain queue may drain on a transient WaitUntilNear blip mid-travel.
                if (vnav.IsRunning() || vnav.IsPathfinding())
                {
                    return;
                }

                var destination = targetPotionFate.StartPosition ?? Vector3.Zero;
                // Wider than the chain's 3f arrival distance so small drift doesn't trigger another nav. Matches the camp threshold in ShouldPrepositionForPotionFate.
                if (Player.DistanceTo(destination) > 50f)
                {
                    idleTime = 0;
                    Plugin.Chain.Submit(() => module.GetModule<TeleporterModule>().teleporter.BuildSmartTravelChain(
                        vnav, lifestream, destination, targetPotionFate.Aethernet, path: null));
                }

                return;
            }

            if (IsChainActive)
            {
                return;
            }

            if (Activity != null)
            {
                if (Activity.state == ActivityState.Done)
                {
                    Activity = null;
                    return;
                }

                var chain = Activity.GetChain(states);
                if (chain == null)
                {
                    return;
                }

                Plugin.Chain.Submit(chain);
                return;
            }

            if (!module.Config.ShouldDoFates && !module.Config.ShouldDoCriticalEncounters)
            {
                return;
            }

            // Try and get the next activity
            var holdForCache = module.Config.ShouldSkipReturnWithCacheBuff && Player.Status.Has(PlayerStatus.CacheMeIfYouCan);
            Activity ??= module.Config.ShouldPrioritizePotionFates ? FindPotionFate(module, lifestream, vnav) : null;
            if (!holdForCache)
            {
                Activity ??= module.Config.ShouldDoCriticalEncounters ? FindCriticalEncounter(module, lifestream, vnav) : null;
                Activity ??= module.Config.ShouldDoFates ? FindFate(module, lifestream, vnav, ignorePotionFates: module.Config.ShouldPrioritizePotionFates) : null;
            }

            if (Activity != null)
            {
                Svc.Log.Info($"Selected activity: {Activity.GetName()}");
                return;
            }

            var closest = AethernetData.GetClosestToPlayer();
            if (closest.DistanceToPlayer() <= 4.5f)
            {
                return;
            }

            idleTime += framework.UpdateDelta.Milliseconds;
            if (idleTime > 3000)
            {
                idleTime = 0;

                if (holdForCache)
                {
                    return;
                }

                Plugin.Chain.Submit(ChainHelper.ReturnChain(new ReturnChainConfig { ApproachAetheryte = true }));
            }
        }
        finally
        {
            wasPotionPrepositionWindowActive = IsPotionPrepositionWindowActive;
        }
    }

    private static CriticalEncounter? FindCriticalEncounter(AutomatorModule module, Lifestream lifestream, VNavmesh vnav)
    {
        if (!module.TryGetModule<CriticalEncountersModule>(out var source) || source == null)
        {
            return null;
        }

        foreach (var encounter in source.CriticalEncounters.Values)
        {
            if (!module.Config.CriticalEncountersMap.TryGetValue(encounter.DynamicEventId, out var enabled) || !enabled)
            {
                continue;
            }

            if (encounter.State != DynamicEventState.Register)
            {
                continue;
            }

            if (!EventData.CriticalEncounters.TryGetValue(encounter.DynamicEventId, out var data))
            {
                continue;
            }

            return new CriticalEncounter(data, lifestream, vnav, module, source);
        }

        return null;
    }

    private static FateActivity? FindPotionFate(AutomatorModule module, Lifestream lifestream, VNavmesh vnav)
    {
        if (!module.TryGetModule<FatesModule>(out var source) || source == null)
        {
            return null;
        }

        foreach (var fate in source.fates.Values)
        {
            if (!fate.IsPotFate())
            {
                continue;
            }

            if (!module.Config.FatesMap.TryGetValue(fate.Id, out var enabled) || !enabled)
            {
                continue;
            }

            return new FateActivity(fate.Data, lifestream, vnav, module, fate);
        }

        return null;
    }

    private static FateActivity? FindFate(AutomatorModule module, Lifestream lifestream, VNavmesh vnav, bool ignorePotionFates)
    {
        if (!module.TryGetModule<FatesModule>(out var source) || source == null)
        {
            return null;
        }

        foreach (var fate in source.fates.Values)
        {
            if (!module.Config.FatesMap.TryGetValue(fate.Id, out var enabled) || !enabled)
            {
                continue;
            }

            if (ignorePotionFates && fate.IsPotFate())
            {
                continue;
            }

            return new FateActivity(fate.Data, lifestream, vnav, module, fate);
        }

        return null;
    }

    private bool ShouldPrepositionForPotionFate(AutomatorModule module, out EventData targetPotionFate)
    {
        targetPotionFate = default;
        if (!module.Config.ShouldPrioritizePotionFates || !module.Config.ShouldDoFates)
        {
            return false;
        }

        if (!module.TryGetModule<FatesModule>(out var fatesModule) || fatesModule == null)
        {
            return false;
        }

        var leadTime = TimeSpan.FromMinutes(module.Config.EffectivePotionFateLeadTimeMinutes);
        var spawnGrace = TimeSpan.FromMinutes(module.Config.EffectivePotionFateSpawnGraceMinutes);
        var now = DateTimeOffset.UtcNow;
        TimeSpan? nearestEta = null;

        foreach (var fateId in PotionTimerIds.All)
        {
            if (!module.Config.FatesMap.TryGetValue(fateId, out var enabled) || !enabled)
            {
                continue;
            }

            // The predicted spawn just passed but the fate hasn't appeared yet: pot fates often spawn a
            // little late, so keep holding at the spot for a grace window instead of walking away the
            // instant the countdown hits zero. The raw stored spawn time stays in the past until the fate
            // is actually observed (which rolls it forward), so it only matches during this brief window.
            if (spawnGrace > TimeSpan.Zero
                && fatesModule.PotionTimers.TryGetPotionSpawnAt(fateId, out var rawSpawnAt)
                && now >= rawSpawnAt
                && now - rawSpawnAt <= spawnGrace)
            {
                targetPotionFate = EventData.Fates[fateId];
                return true;
            }

            if (!fatesModule.PotionTimers.TryGetPotionPrediction(fateId, out var eta, out _, out _))
            {
                continue;
            }

            if (nearestEta == null || eta < nearestEta)
            {
                nearestEta = eta;
                targetPotionFate = EventData.Fates[fateId];
            }
        }

        if (nearestEta != null && nearestEta.Value <= leadTime)
        {
            return true;
        }

        // Small buffer for "arrived a minute early": if the player is already at the next-upcoming pot fate's
        // spot and its ETA is just past the lead window, hold instead of walking away to walk right back.
        // Bounded so a just-completed fate (ETA rolled to +60m) can't anchor us here — its sibling becomes
        // targetPotionFate via the nearest-ETA scan above, and we won't be within 50f of that sibling's spot.
        var proximityHoldCeiling = leadTime + TimeSpan.FromMinutes(2);
        if (nearestEta != null
            && nearestEta.Value <= proximityHoldCeiling
            && targetPotionFate.StartPosition is { } targetPos
            && Player.DistanceTo(targetPos) <= 50f)
        {
            return true;
        }

        return false;
    }

    private void AbortCurrentActivity(VNavmesh vnav)
    {
        Plugin.Chain.Abort();
        vnav.Stop();
        Activity = null;
    }

    public void Refresh()
    {
        Activity = null;
        idleTime = 0;
        IsPotionPrepositionWindowActive = false;
        PotionPrepositionTargetFateId = null;
        wasPotionPrepositionWindowActive = false;
    }
}

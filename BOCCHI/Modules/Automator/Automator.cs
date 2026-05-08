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

    private int idleTime = 0;

    public void PostUpdate(AutomatorModule module, IFramework framework)
    {
        var vnav = module.GetIPCSubscriber<VNavmesh>();
        var lifestream = module.GetIPCSubscriber<Lifestream>();
        if (!vnav.IsReady() || !lifestream.IsReady())
        {
            return;
        }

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
                var encounter = critical.CriticalEncounters.Values.Last(ev => ev.State != DynamicEventState.Inactive);
                var data = EventData.CriticalEncounters[encounter.DynamicEventId];
                Activity = new CriticalEncounter(data, lifestream, vnav, module, critical);

                if (Activity != null)
                {
                    module.Debug($"Resuming running activity: {Activity.GetName()}");
                }

                return;
            }

            if (states.GetState() == State.InFate)
            {
                Activity ??= module.Config.ShouldPrioritizePotionFates ? FindPotionFate(module, lifestream, vnav) : null;
                Activity ??= FindFate(module, lifestream, vnav, ignorePotionFates: false);

                if (Activity != null)
                {
                    module.Debug($"Resuming running activity: {Activity.GetName()}");
                }

                return;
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

            if (Activity != null && !PotionTimerIds.IsPotionFate(Activity.data.Id))
            {
                module.Debug($"Entering potion pre-position window for {targetPotionFate.InternalName}");
                AbortCurrentActivity(vnav);
            }

            if (IsChainActive)
            {
                return;
            }

            var destination = targetPotionFate.StartPosition ?? Vector3.Zero;
            if (Player.DistanceTo(destination) > 8f)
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
        Activity ??= module.Config.ShouldPrioritizePotionFates ? FindPotionFate(module, lifestream, vnav) : null;
        Activity ??= module.Config.ShouldDoCriticalEncounters ? FindCriticalEncounter(module, lifestream, vnav) : null;
        Activity ??= module.Config.ShouldDoFates ? FindFate(module, lifestream, vnav, ignorePotionFates: module.Config.ShouldPrioritizePotionFates) : null;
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

            Plugin.Chain.Submit(ChainHelper.ReturnChain(new ReturnChainConfig { ApproachAetheryte = true }));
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
        TimeSpan? nearestEta = null;

        foreach (var fateId in PotionTimerIds.All)
        {
            if (!module.Config.FatesMap.TryGetValue(fateId, out var enabled) || !enabled)
            {
                continue;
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

        return nearestEta != null && nearestEta.Value <= leadTime;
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
    }
}

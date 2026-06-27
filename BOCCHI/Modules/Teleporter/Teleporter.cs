using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using BOCCHI.Chains;
using BOCCHI.Data;
using BOCCHI.Enums;
using BOCCHI.Modules.Automator;
using BOCCHI.Modules.StateManager;
using Dalamud.Interface;
using ECommons.Automation.NeoTaskManager;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;
using Ocelot.Chain;
using Ocelot.Chain.ChainEx;
using Ocelot.IPC;

namespace BOCCHI.Modules.Teleporter;

public class Teleporter(TeleporterModule module)
{
    public void NavigateButton(Vector3 destination, string name, string id, Aethernet? aethernet = null, IReadOnlyList<Vector3>? path = null)
    {
        var hasVnav = module.TryGetIPCSubscriber<VNavmesh>(out var vnav) && vnav != null && vnav.IsReady();
        var hasLifestream = module.TryGetIPCSubscriber<Lifestream>(out var lifestream) && lifestream != null && lifestream.IsReady();
        var isReady = hasVnav && hasLifestream;

        if (ImGuiEx.IconButton(FontAwesomeIcon.LocationArrow, $"Navigate##{id}", enabled: isReady))
        {
            Svc.Log.Info($"Navigating to {name} at {destination}");
            Plugin.Chain.Submit(() => BuildSmartTravelChain(vnav!, lifestream!, destination, aethernet, path));
        }

        if (!ImGui.IsItemHovered())
        {
            return;
        }

        if (!isReady)
        {
            ImGui.SetTooltip("Navigation unavailable. Requires vnavmesh and lifestream.");
            return;
        }

        ImGui.SetTooltip($"Navigate to {name}");
    }

    public Chain BuildSmartTravelChain(VNavmesh vnav, Lifestream lifestream, Vector3 destination, Aethernet? preferredAethernet, IReadOnlyList<Vector3>? path)
    {
        var playerShard = AethernetData.GetClosestToPlayer();
        var targetShard = preferredAethernet?.GetData() ?? ZoneData.GetClosestAethernetShard(destination).GetData();
        var navType = SmartNavigation.Decide(Player.Position, destination, targetShard);

        var chain = Chain.Create("Smart Navigate");
        switch (navType)
        {
            case NavigationType.Walk:
                chain
                    .ConditionalThen(_ => ShouldMountToPathfindTo(destination), ChainHelper.MountChain())
                    .Then(GetGroundTravelChain(destination, path));
                break;

            case NavigationType.ReturnWalk:
                chain
                    .Then(ChainHelper.ReturnChain())
                    .ConditionalThen(_ => ShouldMountToPathfindTo(destination), ChainHelper.MountChain())
                    .Then(GetGroundTravelChain(destination, path));
                break;

            case NavigationType.ReturnTeleportWalk:
                chain
                    .Then(ChainHelper.ReturnChain(new ReturnChainConfig { ApproachAetheryte = true }))
                    .Then(ChainHelper.TeleportChain(targetShard.Aethernet))
                    .Then(new TaskManagerTask(() => !lifestream.IsBusy(), new TaskManagerConfiguration { TimeLimitMS = 30000 }))
                    .ConditionalThen(_ => ShouldMountToPathfindTo(destination), ChainHelper.MountChain())
                    .Then(GetGroundTravelChain(destination, path));
                break;

            case NavigationType.WalkTeleportWalk:
                chain
                    .Then(ChainHelper.PathfindToAndWait(playerShard.Position, AethernetData.DISTANCE))
                    .Then(ChainHelper.TeleportChain(targetShard.Aethernet))
                    .Then(new TaskManagerTask(() => !lifestream.IsBusy(), new TaskManagerConfiguration { TimeLimitMS = 30000 }))
                    .ConditionalThen(_ => ShouldMountToPathfindTo(destination), ChainHelper.MountChain())
                    .Then(GetGroundTravelChain(destination, path));
                break;

            default:
                throw new ArgumentOutOfRangeException();
        }

        return chain;
    }

    private bool ShouldMountToPathfindTo(Vector3 destination)
    {
        if (!module.Config.ShouldMount)
        {
            return false;
        }

        return Vector3.Distance(Player.Position, destination) > 20f;
    }

    private static Func<Chain> GetGroundTravelChain(Vector3 destination, IReadOnlyList<Vector3>? path)
    {
        if (path == null || path.Count <= 0)
        {
            return ChainHelper.PathfindToAndWait(destination, 3f);
        }

        return () =>
        {
            var chain = Chain.Create("SmartNavigate:Path");
            foreach (var point in path.Where(point => point != Vector3.Zero))
            {
                chain.Then(ChainHelper.PathfindToAndWait(point, 3f));
            }
            return chain;
        };
    }

    public void Button(Aethernet? aethernet, Vector3 destination, string name, string id, EventData ev)
    {
        if (!module.TryGetIPCSubscriber<VNavmesh>(out var vnav) || vnav == null || !vnav.IsReady())
        {
            return;
        }

        if (aethernet == null)
        {
            aethernet = ZoneData.GetClosestAethernetShard(destination);
        }

        OcelotUi.Indent(() =>
        {
            PathfindingButton(destination, name, id, ev);
            TeleportButton((Aethernet)aethernet, destination, name, id, ev);
        });
    }

    private void PathfindingButton(Vector3 destination, string name, string id, EventData ev)
    {
        if (!module.TryGetIPCSubscriber<VNavmesh>(out var vnav) || vnav == null || !vnav.IsReady())
        {
            return;
        }

        if (ImGuiEx.IconButton(FontAwesomeIcon.Running, $"{name}##{id}"))
        {
            Svc.Log.Info($"Pathfinding to {name} at {destination}");

            Plugin.Chain.Submit(() => Chain.Create("Pathfinding")
                .Then(new PathfindingChain(vnav, destination, ev, 20f))
                .ConditionalThen(_ => module.Config.ShouldMount, ChainHelper.MountChain())
                .WaitUntilNear(vnav, destination, 205f)
            );
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip($"Pathfind to {name}");
        }

        if (!module.TryGetIPCSubscriber<Lifestream>(out var lifestream) || lifestream == null || !lifestream.IsReady())
        {
            return;
        }

        ImGui.SameLine();
    }

    private void TeleportButton(Aethernet aethernet, Vector3 destination, string name, string id, EventData ev)
    {
        if (!module.TryGetIPCSubscriber<Lifestream>(out var lifestream) || lifestream == null || !lifestream.IsReady())
        {
            return;
        }

        var isNearShards = ZoneData.GetNearbyAethernetShards().Any();
        var isNearCurrentShard = ZoneData.IsNearAethernetShard(aethernet);

        if (ImGuiEx.IconButton(FontAwesomeIcon.LocationArrow, $"{name}##{id}", enabled: isNearShards && !isNearCurrentShard))
        {
            Chain Factory()
            {
                var chain = Chain.Create("Teleport Sequence")
                    .Then(ChainHelper.TeleportChain(aethernet))
                    .Debug("Waiting for lifestream to not be 'busy'")
                    .Then(new TaskManagerTask(() => !lifestream.IsBusy(), new TaskManagerConfiguration { TimeLimitMS = 30000 }));

                if (module.TryGetIPCSubscriber<VNavmesh>(out var vnav) && vnav != null && vnav.IsReady())
                {
                    chain.RunIf(() => module.Config.PathToDestination)
                        .Then(new PathfindingChain(vnav, destination, ev, 20f))
                        .ConditionalThen(_ => module.Config.ShouldMount, ChainHelper.MountChain())
                        .WaitUntilNear(vnav, destination, 20f);
                }

                return chain;
            }

            Plugin.Chain.Submit(Factory);
        }

        if (!ImGui.IsItemHovered())
        {
            return;
        }

        if (!isNearShards)
        {
            ImGui.SetTooltip($"You must be near an aetheryte to teleport");
        }
        else if (isNearCurrentShard)
        {
            ImGui.SetTooltip($"You're already at this aetheryte");
        }
        else
        {
            ImGui.SetTooltip($"Teleport to {aethernet.ToFriendlyString()}");
        }
    }

    public void OnFateEnd(StateManagerModule states)
    {
        if (module.GetModule<AutomatorModule>().IsEnabled)
        {
            return;
        }

        if (!module.Config.ReturnAfterFate)
        {
            return;
        }

        Return();
    }

    public void OnCriticalEncounterEnd(StateManagerModule states)
    {
        if (module.GetModule<AutomatorModule>().IsEnabled)
        {
            return;
        }

        if (!module.Config.ReturnAfterCriticalEncounter)
        {
            return;
        }

        Return();
    }

    public void Return()
    {
        if (ZoneData.IsInForkedTower())
        {
            return;
        }

        Plugin.Chain.Submit(ChainHelper.ReturnChain());
    }

    public bool IsReady()
    {
        return module.TryGetIPCSubscriber<Lifestream>(out _);
    }
}

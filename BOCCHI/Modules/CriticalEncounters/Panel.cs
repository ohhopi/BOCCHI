using System;
using System.Linq;
using BOCCHI.Data;
using BOCCHI.Modules.Teleporter;
using BOCCHI.Ui;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.CriticalEncounters;

public class Panel
{
    public bool Draw(CriticalEncountersModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("critical_encounters", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        var active = module.CriticalEncounters.Values.Count(ev => ev.State != DynamicEventState.Inactive);
        if (active <= 0)
        {
            ImGui.SameLine();
            ImGui.TextUnformatted(module.T("panel.none"));
            return true;
        }

        OcelotUi.Indent(() =>
        {
            foreach (var ev in module.CriticalEncounters.Values)
            {
                if (!ZoneData.IsInOccultCrescent())
                {
                    module.CriticalEncounters.Clear();
                    return;
                }

                if (ev.EventType >= 4)
                {
                    HandleTower(ev, module);
                    continue;
                }

                if (ev.State == DynamicEventState.Inactive)
                {
                    continue;
                }

                if (!EventData.CriticalEncounters.TryGetValue(ev.DynamicEventId, out var data))
                {
                    continue;
                }

                DrawEventRow(ev, data, module);
            }
        });

        return true;
    }

    private static void DrawEventRow(DynamicEvent ev, EventData data, CriticalEncountersModule module)
    {
        var name = ev.Name.ToString();
        var stateText = ev.State switch
        {
            DynamicEventState.Register => FormatRegister(ev, module),
            DynamicEventState.Warmup => $"({module.T("panel.warmup")})",
            DynamicEventState.Battle => FormatBattle(ev, module),
            _ => "",
        };

        if (module.TryGetModule<TeleporterModule>(out var teleporter) && teleporter!.IsReady() && ev.State == DynamicEventState.Register)
        {
            var start = ev.MapMarker.Position;
            teleporter.teleporter.Button(data.Aethernet, start, name, $"ce_{ev.DynamicEventId}", data);
            ImGui.SameLine();
        }

        ImGui.TextUnformatted(string.IsNullOrEmpty(stateText) ? name : $"{name}  {stateText}");

        ImGui.SameLine();
        EventIconRenderer.Drops(data, module.PluginConfig.EventDropConfig, EventIconRenderer.CompactIconSize);
    }

    private static string FormatRegister(DynamicEvent ev, CriticalEncountersModule module)
    {
        var start = DateTimeOffset.FromUnixTimeSeconds(ev.StartTimestamp).DateTime;
        var timeUntilStart = start - DateTime.UtcNow;
        var formattedTime = $"{timeUntilStart.Minutes:D2}:{timeUntilStart.Seconds:D2}";
        return $"({module.T("panel.register")}: {formattedTime})";
    }

    private static string FormatBattle(DynamicEvent ev, CriticalEncountersModule module)
    {
        var text = $"({ev.Progress}%)";
        if (module.Progress.TryGetValue(ev.DynamicEventId, out var progress))
        {
            var estimate = progress.EstimateTimeToCompletion();
            if (estimate != null)
            {
                text += $" ({module.T("panel.estimated")} {estimate.Value:mm\\:ss})";
            }
        }
        return text;
    }


    private static void HandleTower(DynamicEvent ev, CriticalEncountersModule module)
    {
        if (!module.Config.TrackForkedTower || ev.State == DynamicEventState.Battle)
        {
            return;
        }

        OcelotUi.Error("This feature is a work in progress.");

        if (ev.State == DynamicEventState.Inactive)
        {
            ImGui.TextUnformatted($"{ev.Name}:");
            var time = module.Tracker.TowerTimer.GetTimeToForkedTowerSpawn(ev.State);
            ImGui.SameLine();
            ImGui.TextUnformatted($"{time:mm\\:ss}");
        }
        else
        {
            ImGui.TextUnformatted($"{ev.Name}:");
            var time = module.Tracker.TowerTimer.GetTimeRemainingToRegister(ev.State);
            ImGui.SameLine();
            ImGui.TextUnformatted($"{time:mm\\:ss}");
        }

        OcelotUi.Indent(() =>
        {
            ImGui.TextUnformatted($"CE done: {module.Tracker.TowerTimer.CriticalEncountersCompleted}  •  Fates done: {module.Tracker.TowerTimer.FatesCompleted}");
        });

        if (!TowerHelper.IsPlayerNearTower(TowerHelper.TowerType.Blood))
        {
            return;
        }

        OcelotUi.Indent(() =>
        {
            var inZone = TowerHelper.GetPlayersInTowerZone(TowerHelper.TowerType.Blood);
            var nearZone = TowerHelper.GetPlayersNearTowerZone(TowerHelper.TowerType.Blood);
            ImGui.TextUnformatted($"Platform: {inZone} on / {nearZone} near");
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("Includes your character");
            }
        });
    }
}

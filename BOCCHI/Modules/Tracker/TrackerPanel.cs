using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using BOCCHI.Data;
using BOCCHI.Enums;
using BOCCHI.Modules.Teleporter;
using BOCCHI.Modules.Treasure;
using Dalamud.Game.ClientState.Fates;
using Dalamud.Bindings.ImGui;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using Ocelot.Ui;

namespace BOCCHI.Modules.Tracker;

public class TrackerPanel
{
    private static readonly Vector4 InactiveStateColor = new(0.65f, 0.65f, 0.65f, 1f);

    private static readonly Vector4 RegisteringStateColor = new(0.90f, 0.70f, 0.35f, 1f);

    private static readonly Vector4 ActiveStateColor = new(0.38f, 0.78f, 0.54f, 1f);

    public void Draw(TrackerModule module)
    {
        var visible = ImGui.BeginChild("TrackerContent##OCH", new Vector2(0, 0), false, ImGuiWindowFlags.AlwaysVerticalScrollbar);
        if (visible)
        {
            OcelotUi.Indent(() =>
            {
                DrawCriticalEncounters(module);

                OcelotUi.VSpace();
                DrawFates(module);

                OcelotUi.VSpace();
                DrawFreelancerCounts(module);

                OcelotUi.VSpace();
                DrawActiveChests(module);

                OcelotUi.VSpace();
                DrawActiveCarrots(module);
            });
        }

        ImGui.EndChild();
    }

    private void DrawFreelancerCounts(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.freelancer.title")}:");
        OcelotUi.Indent(() =>
        {
            if (!module.TryGetModule<TreasureModule>(out var treasureModule) || treasureModule == null || !treasureModule.Tracker.CountInitialised)
            {
                OcelotUi.LabelledValue(module.T("panel.freelancer.status"), module.T("panel.common.unknown"));
                return;
            }

            var bronze = treasureModule.Tracker.BronzeChests;
            var silver = treasureModule.Tracker.SilverChests;
            var total = bronze + silver;

            OcelotUi.LabelledValue(module.T("panel.freelancer.bronze"), $"{bronze}/30");
            OcelotUi.LabelledValue(module.T("panel.freelancer.silver"), $"{silver}/8");
            OcelotUi.LabelledValue(module.T("panel.freelancer.total"), $"{total}/38");
        });
    }

    private void DrawActiveChests(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.chests.title")}:");

        var chests = module.Runtime.ActiveChests
            .OrderBy(entry => DistanceToPlayer(entry.Position))
            .ToList();

        if (chests.Count <= 0)
        {
            OcelotUi.Indent(() => ImGui.TextUnformatted(module.T("panel.chests.none")));
            return;
        }

        if (!ImGui.BeginTable("TrackerChests##OCH", 4, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
        {
            return;
        }

        ImGui.TableSetupColumn(module.T("panel.chests.columns.type"));
        ImGui.TableSetupColumn(module.T("panel.common.location"));
        ImGui.TableSetupColumn(module.T("panel.common.distance"));
        ImGui.TableSetupColumn(module.T("panel.common.last_seen"));
        ImGui.TableHeadersRow();

        module.TryGetModule<TeleporterModule>(out var teleporterModule);

        foreach (var chest in chests)
        {
            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            DrawNavigateButton(teleporterModule, chest.Position, chest.Label, $"tracker_chest_{chest.ObjectKey}");
            ImGui.SameLine();
            ImGui.TextUnformatted(chest.Label);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(FormatPosition(chest.Position));

            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{DistanceToPlayer(chest.Position):F1}m");

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(chest.LastSeenAt.LocalDateTime.ToString("HH:mm:ss"));
        }

        ImGui.EndTable();
    }

    private void DrawActiveCarrots(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.carrots.title")}:");

        var carrots = module.Runtime.ActiveCarrots
            .OrderBy(entry => DistanceToPlayer(entry.Position))
            .ToList();

        if (carrots.Count <= 0)
        {
            OcelotUi.Indent(() => ImGui.TextUnformatted(module.T("panel.carrots.none")));
            return;
        }

        if (!ImGui.BeginTable("TrackerCarrots##OCH", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
        {
            return;
        }

        ImGui.TableSetupColumn(module.T("panel.common.location"));
        ImGui.TableSetupColumn(module.T("panel.common.distance"));
        ImGui.TableSetupColumn(module.T("panel.common.last_seen"));
        ImGui.TableHeadersRow();

        module.TryGetModule<TeleporterModule>(out var teleporterModule);

        foreach (var carrot in carrots)
        {
            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            DrawNavigateButton(teleporterModule, carrot.Position, "Carrot", $"tracker_carrot_{carrot.ObjectKey}");
            ImGui.SameLine();
            ImGui.TextUnformatted(FormatPosition(carrot.Position));

            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{DistanceToPlayer(carrot.Position):F1}m");

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(carrot.LastSeenAt.LocalDateTime.ToString("HH:mm:ss"));
        }

        ImGui.EndTable();
    }

    private void DrawFates(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.fates.title")}:");

        var activeFates = Svc.Fates
            .Where(fate => EventData.Fates.ContainsKey((uint)fate.FateId))
            .ToDictionary(fate => (uint)fate.FateId, fate => fate);

        if (!ImGui.BeginTable(
                "TrackerFates##OCH",
                10,
                ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.Resizable
            ))
        {
            return;
        }

        ImGui.TableSetupColumn(module.T("panel.fates.columns.fate"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.state"), ImGuiTableColumnFlags.WidthFixed, 110f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.progress"), ImGuiTableColumnFlags.WidthFixed, 85f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.eta"), ImGuiTableColumnFlags.WidthFixed, 110f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.until_start"), ImGuiTableColumnFlags.WidthFixed, 110f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.until_spawn"), ImGuiTableColumnFlags.WidthFixed, 110f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.remaining"), ImGuiTableColumnFlags.WidthFixed, 110f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.popped_lt"), ImGuiTableColumnFlags.WidthFixed, 115f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.respawn"), ImGuiTableColumnFlags.WidthFixed, 85f);
        ImGui.TableSetupColumn(module.T("panel.fates.columns.next_pop_lt"), ImGuiTableColumnFlags.WidthFixed, 115f);
        ImGui.TableHeadersRow();

        module.TryGetModule<TeleporterModule>(out var teleporterModule);

        foreach (var data in EventData.Fates.Values.OrderBy(fate => fate.InternalName))
        {
            var isActive = activeFates.TryGetValue(data.Id, out var activeFate);
            var state = module.T("panel.common.inactive");
            var progress = "-";

            if (isActive)
            {
                try
                {
                    state = activeFate!.State.ToString();
                    progress = $"{activeFate.Progress}%";
                }
                catch (AccessViolationException)
                {
                    isActive = false;
                    state = module.T("panel.common.inactive");
                    progress = "-";
                }
            }

            var completionEta = module.Runtime.TryGetFateCompletionEta(data.Id, out var estimatedCompletion)
                ? FormatCountdown(estimatedCompletion, module.T("panel.common.ready"))
                : "-";

            var untilStart = "-";
            if (isActive)
            {
                try
                {
                    if (activeFate!.State == FateState.Preparing)
                    {
                        var startsAt = DateTimeOffset.FromUnixTimeSeconds(activeFate.StartTimeEpoch);
                        untilStart = FormatCountdown(startsAt - DateTimeOffset.UtcNow, module.T("panel.common.ready"));
                    }
                }
                catch (AccessViolationException)
                {
                    untilStart = "-";
                }
            }

            var untilSpawn = "-";
            var nextSpawn = "-";
            if (!isActive && module.Runtime.TryGetFateNextSpawn(data.Id, out var timeUntilSpawn, out var nextSpawnAt))
            {
                untilSpawn = FormatCountdown(timeUntilSpawn, module.T("panel.common.ready"));
                nextSpawn = FormatLocalTime(nextSpawnAt);
            }

            var remaining = "-";
            if (isActive)
            {
                try
                {
                    remaining = FormatCountdown(TimeSpan.FromSeconds(activeFate!.TimeRemaining), module.T("panel.common.ready"));
                }
                catch (AccessViolationException)
                {
                    remaining = "-";
                }
            }

            var lastPop = module.Runtime.TryGetFateLastPop(data.Id, out var lastPopAt)
                ? FormatLocalTime(lastPopAt)
                : "-";

            var respawn = module.Runtime.TryGetFateRespawn(data.Id, out var respawnTime)
                ? $"{Math.Round(respawnTime.TotalMinutes)}m"
                : "-";

            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            DrawNavigateButton(teleporterModule, data.StartPosition ?? Vector3.Zero, data.InternalName, $"tracker_fate_{data.Id}", data.Aethernet, data.PathPositions);
            ImGui.SameLine();
            ImGui.TextUnformatted(data.InternalName);

            ImGui.TableNextColumn();
            DrawStateText(state, isActive ? GetFateStateColor(activeFate!.State) : InactiveStateColor);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(progress);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(completionEta);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(untilStart);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(untilSpawn);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(remaining);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(lastPop);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(respawn);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(nextSpawn);
        }

        ImGui.EndTable();
    }

    private void DrawCriticalEncounters(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.critical_encounters.title")}:");

        if (!ImGui.BeginTable(
                "TrackerCriticalEncounters##OCH",
                8,
                ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.Resizable
            ))
        {
            ImGui.TextUnformatted("CE table unavailable.");
            return;
        }

        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.ce"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.spawned_by"), ImGuiTableColumnFlags.WidthFixed, 180f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.state"), ImGuiTableColumnFlags.WidthFixed, 95f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.progress"), ImGuiTableColumnFlags.WidthFixed, 150f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.until_start"), ImGuiTableColumnFlags.WidthFixed, 110f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.until_spawn"), ImGuiTableColumnFlags.WidthFixed, 200f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.popped_lt"), ImGuiTableColumnFlags.WidthFixed, 115f);
        ImGui.TableSetupColumn(module.T("panel.critical_encounters.columns.respawn"), ImGuiTableColumnFlags.WidthFixed, 80f);
        ImGui.TableHeadersRow();

        module.TryGetModule<TeleporterModule>(out var teleporterModule);

        foreach (var definition in TrackerCriticalEncounterDefinitions.All)
        {
            var criticalEncounterName = EventData.CriticalEncounters.TryGetValue(definition.Id, out var data)
                ? data.InternalName
                : definition.Id.ToString();

            var spawnedBy = definition.SpawnedBy;
            if (!string.IsNullOrWhiteSpace(spawnedBy) && definition.TriggerLevel.HasValue)
            {
                spawnedBy = $"{spawnedBy} ({definition.TriggerLevel.Value})";
            }

            var isActive = module.Runtime.CriticalEncounters.TryGetValue(definition.Id, out var encounter);
            var state = isActive ? encounter.State : DynamicEventState.Inactive;

            var progress = "-";
            if (isActive && state == DynamicEventState.Battle)
            {
                progress = $"{encounter.Progress}%";
            }

            if (module.Runtime.TryGetCriticalEncounterCompletionEta(definition.Id, out var estimatedCompletion))
            {
                progress = $"{progress} ({FormatCountdown(estimatedCompletion, module.T("panel.common.ready"))})";
            }

            var untilStart = "-";
            if (module.Runtime.TryGetCriticalEncounterUntilStart(definition.Id, out var timeUntilStart))
            {
                untilStart = FormatCountdown(timeUntilStart, module.T("panel.common.ready"));
            }
            else if (isActive && state == DynamicEventState.Warmup)
            {
                untilStart = module.T("panel.common.starting");
            }

            var untilSpawn = "-";
            if (
                module.Runtime.HasSeenCriticalEncounter(definition.Id)
                && state == DynamicEventState.Inactive
                && module.Runtime.TryGetCriticalEncounterNextSpawn(definition.Id, out var timeUntilSpawn, out var nextSpawnAt)
            )
            {
                untilSpawn = $"{FormatCountdown(timeUntilSpawn, module.T("panel.common.ready"))} ({FormatLocalTime(nextSpawnAt)})";
            }

            var lastPop = module.Runtime.HasSeenCriticalEncounter(definition.Id) && module.Runtime.TryGetCriticalEncounterLastPop(definition.Id, out var lastPopAt)
                ? FormatLocalTime(lastPopAt)
                : "-";

            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            DrawNavigateButton(teleporterModule, data.StartPosition ?? Vector3.Zero, criticalEncounterName, $"tracker_ce_{definition.Id}", data.Aethernet, data.PathPositions);
            ImGui.SameLine();
            ImGui.TextUnformatted(criticalEncounterName);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(spawnedBy);

            ImGui.TableNextColumn();
            DrawStateText(state.ToString(), GetCriticalEncounterStateColor(state));

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(progress);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(untilStart);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(untilSpawn);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(lastPop);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{definition.RespawnMinutes}m");
        }

        ImGui.EndTable();
    }

    private static string FormatPosition(Vector3 position)
    {
        return $"({position.X:F1}, {position.Y:F1}, {position.Z:F1})";
    }

    private static float DistanceToPlayer(Vector3 position)
    {
        if (!Player.Available)
        {
            return 0f;
        }

        return Vector3.Distance(Player.Position, position);
    }

    private static string FormatLocalTime(DateTimeOffset time)
    {
        return time.LocalDateTime.ToString("hh:mm tt");
    }

    private static string FormatCountdown(TimeSpan value, string readyLabel)
    {
        if (value <= TimeSpan.Zero)
        {
            return readyLabel;
        }

        if (value.TotalHours >= 1)
        {
            return $"{(int)value.TotalHours:D2}:{value.Minutes:D2}:{value.Seconds:D2}";
        }

        return $"{value.Minutes:D2}:{value.Seconds:D2}";
    }

    private static void DrawStateText(string text, Vector4 color)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
    }

    private static Vector4 GetFateStateColor(FateState state)
    {
        return state switch
        {
            FateState.Preparing => RegisteringStateColor,
            FateState.Running => ActiveStateColor,
            _ => InactiveStateColor,
        };
    }

    private static Vector4 GetCriticalEncounterStateColor(DynamicEventState state)
    {
        return state switch
        {
            DynamicEventState.Register or DynamicEventState.Warmup => RegisteringStateColor,
            DynamicEventState.Battle => ActiveStateColor,
            _ => InactiveStateColor,
        };
    }

    private static void DrawNavigateButton(
        TeleporterModule? teleporterModule,
        Vector3 destination,
        string name,
        string id,
        Aethernet? preferredAethernet = null,
        IReadOnlyList<Vector3>? path = null)
    {
        if (teleporterModule == null || destination == Vector3.Zero)
        {
            ImGui.TextUnformatted("-");
            return;
        }

        teleporterModule.teleporter.NavigateButton(destination, name, id, preferredAethernet, path);
    }
}

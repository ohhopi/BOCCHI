using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using BOCCHI.Data;
using BOCCHI.Enums;
using BOCCHI.Modules.Fates;
using BOCCHI.Modules.Teleporter;
using BOCCHI.Modules.Treasure;
using BOCCHI.Ui;
using Dalamud.Game.ClientState.Fates;
using Dalamud.Bindings.ImGui;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using Ocelot.Ui;

namespace BOCCHI.Modules.Tracker;

public class TrackerPanel
{
    private static readonly Vector4 ActiveStateColor = new(0.38f, 0.78f, 0.54f, 1f);

    private const uint ForkedTowerCriticalEncounterId = 48;

    private const float TableOuterBorderWidth = 2f;

    public void Draw(TrackerModule module)
    {
        var visible = ImGui.BeginChild("TrackerContent##OCH", new Vector2(0, 0), false, ImGuiWindowFlags.AlwaysVerticalScrollbar);
        if (visible)
        {
            OcelotUi.Indent(() =>
            {
                var anyTopRow = module.Config.ShowForkedTowerCard || module.Config.ShowPotFateCard;
                if (anyTopRow)
                {
                    DrawTopRow(module);
                    OcelotUi.VSpace();
                }

                if (module.Config.ShowEncounterHistory)
                {
                    DrawCriticalEncounters(module);
                    OcelotUi.VSpace();
                }

                if (module.Config.ShowFateHistory)
                {
                    DrawFates(module);
                    OcelotUi.VSpace();
                }

                if (module.Config.ShowFreelancerCounts)
                {
                    DrawFreelancerCounts(module);
                    OcelotUi.VSpace();
                }

                if (module.Config.ShowActiveChests)
                {
                    DrawActiveChests(module);
                    OcelotUi.VSpace();
                }

                if (module.Config.ShowActiveCarrots)
                {
                    DrawActiveCarrots(module);
                }
            });
        }

        ImGui.EndChild();
    }

    private void DrawTopRow(TrackerModule module)
    {
        var showTower = module.Config.ShowForkedTowerCard;
        var showPot = module.Config.ShowPotFateCard;
        var cols = (showTower ? 1 : 0) + (showPot ? 1 : 0);
        if (cols == 0)
        {
            return;
        }

        if (!ImGui.BeginTable("TrackerTopRow##OCH", cols, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.BordersInnerV))
        {
            return;
        }

        ImGui.TableNextRow();

        if (showTower)
        {
            ImGui.TableNextColumn();
            DrawForkedTowerCard(module);
        }

        if (showPot)
        {
            ImGui.TableNextColumn();
            DrawPotFateCard(module);
        }

        ImGui.EndTable();
    }

    private void DrawForkedTowerCard(TrackerModule module)
    {
        OcelotUi.Title(module.T("panel.forked_tower.title"));

        var lastSeen = module.Runtime.HasSeenCriticalEncounter(ForkedTowerCriticalEncounterId)
                       && module.Runtime.TryGetCriticalEncounterLastPop(ForkedTowerCriticalEncounterId, out var lastPopAt)
            ? FormatLocalTime(lastPopAt)
            : "—";
        OcelotUi.LabelledValue(module.T("panel.forked_tower.last_seen"), lastSeen);

        OcelotUi.LabelledValue(module.T("panel.forked_tower.previous_respawns"), module.T("panel.forked_tower.none_recorded"));

        if (ImGui.CollapsingHeader($"{module.T("panel.forked_tower.spawn_prediction")}##forked_tower"))
        {
            OcelotUi.Indent(() =>
            {
                if (module.Runtime.HasSeenCriticalEncounter(ForkedTowerCriticalEncounterId)
                    && module.Runtime.TryGetCriticalEncounterNextSpawn(ForkedTowerCriticalEncounterId, out var eta, out var nextSpawnAt))
                {
                    OcelotUi.LabelledValue(
                        module.T("panel.forked_tower.next_spawn"),
                        $"{FormatLocalTime(nextSpawnAt)} ({FormatCountdown(eta, module.T("panel.common.ready"))})"
                    );
                }
                else
                {
                    ImGui.TextUnformatted("—");
                }
            });
        }
    }

    private void DrawPotFateCard(TrackerModule module)
    {
        OcelotUi.Title(module.T("panel.pot_fate.title"));

        if (!module.TryGetModule<FatesModule>(out var fatesModule) || fatesModule == null)
        {
            ImGui.TextUnformatted("—");
            return;
        }

        var hasPersistent = fatesModule.PotionTimers.TryGetPotionPrediction(PotionTimerIds.PersistentPotsFateId, out var persistentEta, out _, out _);
        var hasPleading = fatesModule.PotionTimers.TryGetPotionPrediction(PotionTimerIds.PleadingPotsFateId, out var pleadingEta, out _, out _);

        uint? selectedFateId = null;
        var selectedEta = TimeSpan.Zero;

        if (hasPersistent && hasPleading)
        {
            if (persistentEta <= pleadingEta)
            {
                selectedFateId = PotionTimerIds.PersistentPotsFateId;
                selectedEta = persistentEta;
            }
            else
            {
                selectedFateId = PotionTimerIds.PleadingPotsFateId;
                selectedEta = pleadingEta;
            }
        }
        else if (hasPersistent)
        {
            selectedFateId = PotionTimerIds.PersistentPotsFateId;
            selectedEta = persistentEta;
        }
        else if (hasPleading)
        {
            selectedFateId = PotionTimerIds.PleadingPotsFateId;
            selectedEta = pleadingEta;
        }

        var labelKey = selectedFateId == PotionTimerIds.PleadingPotsFateId
            ? "panel.pot_fate.pleading_label"
            : "panel.pot_fate.persistent_label";
        OcelotUi.LabelledValue(module.T("panel.pot_fate.fate"), module.T(labelKey));

        var spawnText = selectedFateId.HasValue
            ? FormatCountdown(selectedEta, module.T("panel.common.ready"))
            : "—";
        OcelotUi.LabelledValue(module.T("panel.pot_fate.spawns_in"), spawnText);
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
        var mapId = Svc.ClientState.MapId;

        foreach (var chest in chests)
        {
            ImGui.TableNextRow();

            var chestLabel = module.T(chest.Label);
            ImGui.TableNextColumn();
            DrawNavigateButton(teleporterModule, chest.Position, chestLabel, $"tracker_chest_{chest.ObjectKey}");
            ImGui.SameLine();
            MapFlagButton.Draw(chest.Position, chestLabel, $"tracker_chest_{chest.ObjectKey}");
            ImGui.SameLine();
            ImGui.TextUnformatted(chestLabel);

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(MapCoord.FormatWorldAsMap(chest.Position, mapId));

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
        var mapId = Svc.ClientState.MapId;

        foreach (var carrot in carrots)
        {
            ImGui.TableNextRow();

            var carrotLabel = module.T(carrot.Label);
            ImGui.TableNextColumn();
            DrawNavigateButton(teleporterModule, carrot.Position, carrotLabel, $"tracker_carrot_{carrot.ObjectKey}");
            ImGui.SameLine();
            MapFlagButton.Draw(carrot.Position, carrotLabel, $"tracker_carrot_{carrot.ObjectKey}");
            ImGui.SameLine();
            ImGui.TextUnformatted(MapCoord.FormatWorldAsMap(carrot.Position, mapId));

            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{DistanceToPlayer(carrot.Position):F1}m");

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(carrot.LastSeenAt.LocalDateTime.ToString("HH:mm:ss"));
        }

        ImGui.EndTable();
    }

    private void DrawFates(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.fate_history.title")}:");

        var activeFates = Svc.Fates
            .Where(fate => EventData.Fates.ContainsKey((uint)fate.FateId))
            .ToDictionary(fate => (uint)fate.FateId, fate => fate);

        const int columnCount = 2;
        const float lastSeenWidth = 115f;
        const float fateMinWidth = 300f;
        var rows = EventData.Fates.Values.OrderBy(fate => fate.InternalName).ToList();

        var style = ImGui.GetStyle();
        var perColumnPadding = style.CellPadding.X * 2f;
        var tableOverhead = perColumnPadding * columnCount + TableOuterBorderWidth;
        var avail = ImGui.GetContentRegionAvail().X;
        var fateColumnWidth = Math.Max(fateMinWidth, avail - lastSeenWidth - tableOverhead);
        var childHeight = ComputeTableChildHeight(rows.Count, style);

        var visible = ImGui.BeginChild("TrackerFatesScroll##OCH", new Vector2(0, childHeight), false, ImGuiWindowFlags.HorizontalScrollbar);
        if (visible && ImGui.BeginTable(
                "TrackerFates##OCH",
                columnCount,
                ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg))
        {
            ImGui.TableSetupColumn(module.T("panel.fate_history.columns.fate"), ImGuiTableColumnFlags.WidthFixed, fateColumnWidth);
            ImGui.TableSetupColumn(module.T("panel.fate_history.columns.last_seen"), ImGuiTableColumnFlags.WidthFixed, lastSeenWidth);
            ImGui.TableHeadersRow();

            module.TryGetModule<TeleporterModule>(out var teleporterModule);

            var rowAliveBg = ImGui.GetColorU32(new Vector4(ActiveStateColor.X, ActiveStateColor.Y, ActiveStateColor.Z, 0.30f));

            foreach (var data in rows)
            {
                var isActive = activeFates.TryGetValue(data.Id, out var activeFate);
                var isRunning = false;

                if (isActive)
                {
                    try
                    {
                        isRunning = activeFate!.State == FateState.Running;
                    }
                    catch (AccessViolationException)
                    {
                        isActive = false;
                        isRunning = false;
                    }
                }

                var lastSeen = isRunning
                    ? module.T("panel.common.alive")
                    : module.Runtime.TryGetFateLastPop(data.Id, out var lastPopAt)
                        ? FormatLocalTime(lastPopAt)
                        : "-";

                ImGui.TableNextRow();

                if (isRunning)
                {
                    ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, rowAliveBg);
                }

                ImGui.TableNextColumn();
                DrawNavigateButton(teleporterModule, data.StartPosition ?? Vector3.Zero, data.InternalName, $"tracker_fate_{data.Id}", data.Aethernet, data.PathPositions);
                if (data.StartPosition.HasValue)
                {
                    ImGui.SameLine();
                    MapFlagButton.Draw(data.StartPosition.Value, data.InternalName, $"tracker_fate_{data.Id}");
                }
                ImGui.SameLine();
                ImGui.TextUnformatted(data.InternalName);

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(lastSeen);
            }

            ImGui.EndTable();
        }
        ImGui.EndChild();
    }

    private void DrawCriticalEncounters(TrackerModule module)
    {
        OcelotUi.Title($"{module.T("panel.encounter_history.title")}:");

        var showSpawnPrediction = module.Config.ShowSpawnPredictionColumn;
        var columnCount = showSpawnPrediction ? 5 : 4;
        const float triggerWidth = 180f;
        const float popTimerWidth = 200f;
        const float lastSeenWidth = 115f;
        const float spawnPredictionWidth = 140f;
        const float encounterMinWidth = 220f;
        var rows = TrackerCriticalEncounterDefinitions.All.Where(d => d.Id != ForkedTowerCriticalEncounterId).ToList();

        var style = ImGui.GetStyle();
        var perColumnPadding = style.CellPadding.X * 2f;
        var tableOverhead = perColumnPadding * columnCount + TableOuterBorderWidth;
        var fixedColumns = triggerWidth + popTimerWidth + lastSeenWidth + (showSpawnPrediction ? spawnPredictionWidth : 0f);
        var avail = ImGui.GetContentRegionAvail().X;
        var encounterColumnWidth = Math.Max(encounterMinWidth, avail - fixedColumns - tableOverhead);
        var childHeight = ComputeTableChildHeight(rows.Count, style);

        var visible = ImGui.BeginChild("TrackerCriticalEncountersScroll##OCH", new Vector2(0, childHeight), false, ImGuiWindowFlags.HorizontalScrollbar);
        if (visible && ImGui.BeginTable(
                "TrackerCriticalEncounters##OCH",
                columnCount,
                ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg))
        {
            ImGui.TableSetupColumn(module.T("panel.encounter_history.columns.encounter"), ImGuiTableColumnFlags.WidthFixed, encounterColumnWidth);
            ImGui.TableSetupColumn(module.T("panel.encounter_history.columns.trigger"), ImGuiTableColumnFlags.WidthFixed, triggerWidth);
            ImGui.TableSetupColumn(module.T("panel.encounter_history.columns.pop_timer"), ImGuiTableColumnFlags.WidthFixed, popTimerWidth);
            ImGui.TableSetupColumn(module.T("panel.encounter_history.columns.last_seen"), ImGuiTableColumnFlags.WidthFixed, lastSeenWidth);
            if (showSpawnPrediction)
            {
                ImGui.TableSetupColumn(module.T("panel.encounter_history.columns.spawn_prediction"), ImGuiTableColumnFlags.WidthFixed, spawnPredictionWidth);
            }
            ImGui.TableHeadersRow();

            module.TryGetModule<TeleporterModule>(out var teleporterModule);

            var rowAliveBg = ImGui.GetColorU32(new Vector4(ActiveStateColor.X, ActiveStateColor.Y, ActiveStateColor.Z, 0.30f));

            foreach (var definition in rows)
            {
                var criticalEncounterName = EventData.CriticalEncounters.TryGetValue(definition.Id, out var data)
                    ? data.InternalName
                    : definition.Id.ToString();

                var trigger = definition.SpawnedBy;
                if (!string.IsNullOrWhiteSpace(trigger) && definition.TriggerLevel.HasValue)
                {
                    trigger = $"{trigger} ({definition.TriggerLevel.Value})";
                }

                var isActive = module.Runtime.CriticalEncounters.TryGetValue(definition.Id, out var encounter);
                var state = isActive ? encounter.State : DynamicEventState.Inactive;

                var popTimer = "-";
                if (state == DynamicEventState.Battle)
                {
                    popTimer = module.T("panel.common.alive");
                }
                else if (isActive && state == DynamicEventState.Warmup)
                {
                    popTimer = module.T("panel.common.starting");
                }
                else if (module.Runtime.TryGetCriticalEncounterUntilStart(definition.Id, out var timeUntilStart))
                {
                    popTimer = FormatCountdown(timeUntilStart, module.T("panel.common.ready"));
                }
                else if (
                    module.Runtime.HasSeenCriticalEncounter(definition.Id)
                    && state == DynamicEventState.Inactive
                    && module.Runtime.TryGetCriticalEncounterNextSpawn(definition.Id, out var timeUntilSpawn, out _)
                )
                {
                    popTimer = FormatCountdown(timeUntilSpawn, module.T("panel.common.ready"));
                }

                var lastPop = module.Runtime.HasSeenCriticalEncounter(definition.Id) && module.Runtime.TryGetCriticalEncounterLastPop(definition.Id, out var lastPopAt)
                    ? FormatLocalTime(lastPopAt)
                    : "-";

                ImGui.TableNextRow();

                if (state == DynamicEventState.Battle)
                {
                    ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, rowAliveBg);
                }

                ImGui.TableNextColumn();
                DrawNavigateButton(teleporterModule, data.StartPosition ?? Vector3.Zero, criticalEncounterName, $"tracker_ce_{definition.Id}", data.Aethernet, data.PathPositions);
                if (data.StartPosition.HasValue)
                {
                    ImGui.SameLine();
                    MapFlagButton.Draw(data.StartPosition.Value, criticalEncounterName, $"tracker_ce_{definition.Id}");
                }
                ImGui.SameLine();
                ImGui.TextUnformatted(criticalEncounterName);

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(trigger);

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(popTimer);

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(lastPop);

                if (showSpawnPrediction)
                {
                    ImGui.TableNextColumn();
                    var prediction = "-";
                    if (module.Runtime.HasSeenCriticalEncounter(definition.Id)
                        && module.Runtime.TryGetCriticalEncounterNextSpawn(definition.Id, out _, out var nextSpawnAt))
                    {
                        prediction = FormatLocalTime(nextSpawnAt);
                    }
                    ImGui.TextUnformatted(prediction);
                }
            }

            ImGui.EndTable();
        }
        ImGui.EndChild();
    }

    private static float ComputeTableChildHeight(int rowCount, ImGuiStylePtr style)
    {
        var rowHeight = ImGui.GetTextLineHeight() + style.CellPadding.Y * 2f + 1f;
        var headerHeight = ImGui.GetFontSize() + style.FramePadding.Y * 2f + style.CellPadding.Y * 2f;
        var scrollbarHeight = style.ScrollbarSize;
        return headerHeight + (rowCount + 1) * rowHeight + scrollbarHeight + 5f;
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

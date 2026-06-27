using System.Collections.Generic;
using System.Numerics;
using BOCCHI.Modules.Debug.Panels;
using ECommons;
using Dalamud.Bindings.ImGui;
using Ocelot.Modules;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace BOCCHI.Modules.Debug;

#if DEBUG_BUILD
[OcelotModule]
#endif
public class DebugModule(Plugin plugin, Config config) : Module(plugin, config)
{
    private readonly List<Panel> panels =
    [
        new TeleporterPanel(),
        new VnavmeshPanel(),
        new FatesPanel(),
        new CriticalEncountersPanel(),
        new ChainManagerPanel(),
        new EnemyPanel(),
        new StatusPanel(),
        new TargetPanel(),
        new ActivityTargetPanel(),
        new TreasureHuntPanel(),
        new CarrotHuntPanel(),
        new JobLevelPanel(),
    ];

    private int selectedPanelIndex = 0;

    private uint? lastDumpedTerritory;

    public override bool ShouldInitialize
    {
        get => true;
    }

    public override unsafe void PostInitialize()
    {
        if (Plugin.Windows.TryGetWindow<DebugWindow>(out var window) && window != null && !window.IsOpen)
        {
            window.Toggle();
        }
    }

    public void DrawPanels()
    {
        // Determine sizes
        var panelWidth = 200f;
        var spacing = ImGui.GetStyle().ItemSpacing.X;

        ImGui.BeginGroup();

        // Left panel list
        ImGui.BeginChild("PanelList", new Vector2(panelWidth, 0), true);
        for (var i = 0; i < panels.Count; i++)
        {
            var selected = i == selectedPanelIndex;
            if (ImGui.Selectable(panels[i].GetName(), selected))
            {
                selectedPanelIndex = i;
            }
        }

        ImGui.EndChild();

        ImGui.SameLine(0, spacing);

        // Right panel content
        ImGui.BeginGroup();
        ImGui.BeginChild("PanelContent", new Vector2(0, 0), false);
        panels[selectedPanelIndex].Render(this);
        ImGui.EndChild();
        ImGui.EndGroup();

        ImGui.EndGroup();
    }

    public override unsafe void Update(UpdateContext context)
    {
        panels.Each(p => p.Update(this));

        var territory = (uint)Svc.ClientState.TerritoryType;
        if (lastDumpedTerritory == territory)
        {
            return;
        }

        var oc = PublicContentOccultCrescent.GetInstance();
        if (oc == null || !oc->StateLoaded)
        {
            return;
        }

        var shardId = Framework.Instance()->NetworkModuleProxy != null
            ? Framework.Instance()->NetworkModuleProxy->GetCurrentInstance()
            : (short)0;
        var worldId = Player.Object?.CurrentWorld.RowId ?? 0;

        Svc.Log.Info($"[OCH DEBUG] populated territory={territory} world={worldId} shard={shardId}");
        Svc.Log.Info($"[OCH DEBUG]  MKDData.QuestId={oc->MKDData.QuestId} ZoneNameId={oc->MKDData.ZoneNameId}");
        Svc.Log.Info($"[OCH DEBUG]  State.CurrentKnowledge={oc->State.CurrentKnowledge} CurrentSupportJob={oc->State.CurrentSupportJob} KnowledgeLevelSync={oc->State.KnowledgeLevelSync}");
        for (var i = 0; i < 4; i++)
            Svc.Log.Info($"[OCH DEBUG]  string[{i}]={oc->Strings[i].ToString()}");

        var pcDir = EventFramework.Instance()->GetPublicContentDirector();
        if (pcDir != null)
        {
            Svc.Log.Info($"[OCH DEBUG]  PCDir.ContentFinderCondition={pcDir->ContentFinderCondition} Type={pcDir->Type} AdditionalData={pcDir->AdditionalData}");
            Svc.Log.Info($"[OCH DEBUG]  Director.ContentId={pcDir->ContentId} Sequence={pcDir->Sequence} StartTimestamp={pcDir->DirectorStartTimestamp} Title='{pcDir->Title.ToString()}'");
            if (pcDir->EventHandlerInfo != null)
            {
                var eid = pcDir->EventHandlerInfo->EventId;
                Svc.Log.Info($"[OCH DEBUG]  EventHandler.EventId.Id=0x{eid.Id:X8} ({eid.Id}) ContentId={eid.ContentId}");
            }
        }

        lastDumpedTerritory = territory;
    }

    public override void OnTerritoryChanged(uint id)
    {
        panels.Each(p => p.OnTerritoryChanged(id, this));

        Svc.Log.Info($"[OCH DEBUG] territory={id} (struct not yet populated, will dump once StateLoaded)");
        lastDumpedTerritory = null;
    }
}

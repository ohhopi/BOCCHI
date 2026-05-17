using System;
using BOCCHI.Data;
using BOCCHI.Modules.Teleporter;
using Dalamud.Bindings.ImGui;

namespace BOCCHI.Modules.Fates;

public class FatesPanelFateListSection
{
    public void Draw(FatesModule module)
    {
        if (module.tracker.Fates.Count <= 0)
        {
            ImGui.TextUnformatted(module.T("panel.none"));
            return;
        }

        foreach (var fate in module.fates.Values)
        {
            if (!ZoneData.IsInOccultCrescent())
            {
                module.fates.Clear();
                return;
            }

            string label;
            try
            {
                label = $"{fate.Name} ({fate.CurrentProgress}%)";
            }
            catch (AccessViolationException)
            {
                continue;
            }

            var estimate = fate.Progress.EstimateTimeToCompletion();
            if (estimate != null)
            {
                label += $"  ({module.T("panel.estimated")} {estimate.Value:mm\\:ss})";
            }

            if (module.TryGetModule<TeleporterModule>(out var teleporter) && teleporter!.IsReady())
            {
                teleporter.teleporter.Button(fate.Data.Aethernet, fate.StartPosition, fate.Name, $"fate_{fate.Id}", fate.Data);
                ImGui.SameLine();
            }

            ImGui.TextUnformatted(label);

            ImGui.SameLine();
            EventIconRenderer.Drops(fate.Data, module.PluginConfig.EventDropConfig, EventIconRenderer.CompactIconSize);
        }
    }
}

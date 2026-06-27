using System;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Fates;

public class FatesPanelManualTimerSection
{
    public void Draw(FatesModule module)
    {
        if (!ImGui.CollapsingHeader(module.T("panel.manual_timer.label")))
        {
            return;
        }

        var config = module.PluginConfig.FatesConfig;
        OcelotUi.Indent(() =>
        {
            OcelotUi.Title($"{module.T("panel.manual_timer.next_fate")}:");
            ImGui.SameLine();
            var nextIsPersistent = config.ManualNextPotionFateId != PotionTimerIds.PleadingPotsFateId;
            ImGui.SetNextItemWidth(180f);
            var nextLabel = nextIsPersistent
                ? module.T("panel.manual_timer.next_persistent")
                : module.T("panel.manual_timer.next_pleading");
            if (ImGui.BeginCombo("##manual_potion_next_fate", nextLabel))
            {
                if (ImGui.Selectable(module.T("panel.manual_timer.next_persistent"), nextIsPersistent))
                {
                    config.ManualNextPotionFateId = PotionTimerIds.PersistentPotsFateId;
                }

                if (ImGui.Selectable(module.T("panel.manual_timer.next_pleading"), !nextIsPersistent))
                {
                    config.ManualNextPotionFateId = PotionTimerIds.PleadingPotsFateId;
                }

                ImGui.EndCombo();
            }

            OcelotUi.Title($"{module.T("panel.manual_timer.input")}:");
            ImGui.SameLine();
            var staged = config.ManualMinutesUntilNextPotionSpawn;
            ImGui.SetNextItemWidth(120f);
            if (ImGui.InputInt("##manual_potion_minutes", ref staged, 1, 5))
            {
                config.ManualMinutesUntilNextPotionSpawn = Math.Clamp(staged, 0, 60);
            }

            ImGui.SameLine();
            if (ImGui.Button(module.T("panel.manual_timer.apply")))
            {
                var minutes = config.EffectiveManualMinutesUntilNextPotionSpawn;
                config.AppliedManualMinutesUntilNextPotionSpawn = minutes;
                config.ManualPotionTimerAppliedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                module.PluginConfig.Save();
                module.ApplyManualPotionTimer(minutes, config.ManualNextPotionFateId);
            }
        });
    }
}

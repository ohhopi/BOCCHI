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
        var automatorConfig = module.PluginConfig.AutomatorConfig;
        OcelotUi.Indent(() =>
        {
            OcelotUi.Title($"{module.T("panel.manual_timer.enabled")}:");
            ImGui.SameLine();
            var useManualTimer = config.UseManualPotionTimer;
            if (ImGui.Checkbox("##manual_potion_timer_enabled", ref useManualTimer))
            {
                config.UseManualPotionTimer = useManualTimer;
                module.PluginConfig.Save();
            }

            ImGui.SameLine();
            var isActiveOverall = config.UseManualPotionTimer && automatorConfig.ShouldPrioritizePotionFates;
            ImGui.TextUnformatted(isActiveOverall ? module.T("panel.manual_timer.on") : module.T("panel.manual_timer.off"));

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
                config.AppliedManualMinutesUntilNextPotionSpawn = config.EffectiveManualMinutesUntilNextPotionSpawn;
                config.ManualPotionTimerApplyVersion++;
                config.ManualPotionTimerAppliedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                module.PluginConfig.Save();
            }

            OcelotUi.Title($"{module.T("panel.manual_timer.applied")}:");
            ImGui.SameLine();
            ImGui.TextUnformatted($"{config.EffectiveAppliedManualMinutesUntilNextPotionSpawn}m");

            OcelotUi.Title($"{module.T("panel.manual_timer.applied_at")}:");
            ImGui.SameLine();
            ImGui.TextUnformatted(config.ManualPotionTimerAppliedAtUnix > 0
                ? DateTimeOffset.FromUnixTimeSeconds(config.ManualPotionTimerAppliedAtUnix).LocalDateTime.ToString("HH:mm:ss")
                : module.T("panel.manual_timer.never"));
        });
    }
}

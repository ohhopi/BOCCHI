using System;
using BOCCHI.Data;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Automator;

public class Panel
{
    public void Draw(AutomatorModule module)
    {
        OcelotUi.Title($"{module.T("panel.title")}:");
        OcelotUi.Indent(() =>
        {
            OcelotUi.Title($"{module.T("panel.activity.label")}:");
            try
            {
                var name = module.automator.Activity?.GetName() ?? module.T("panel.activity.none");
                ImGui.SameLine();
                ImGui.TextUnformatted(name);
            }
            catch (AccessViolationException)
            {
                return;
            }

            OcelotUi.Title($"{module.T("panel.activity_state.label")}:");
            ImGui.SameLine();
            string activityState;
            if (module.automator.Activity == null && module.automator.IsPotionPrepositionWindowActive)
            {
                activityState = module.T("panel.activity_state.prepositioning");
            }
            else
            {
                activityState = module.automator.Activity?.state.ToLabel() ?? module.T("panel.activity_state.none");
            }
            ImGui.TextUnformatted(activityState);

            OcelotUi.Title($"{module.T("panel.potion_status.label")}:");
            OcelotUi.Indent(() =>
            {
                OcelotUi.Title($"{module.T("panel.potion_status.lock")}:");
                ImGui.SameLine();
                ImGui.TextUnformatted(module.automator.IsPotionPrepositionWindowActive
                    ? module.T("panel.potion_status.lock_active")
                    : module.T("panel.potion_status.lock_inactive"));

                OcelotUi.Title($"{module.T("panel.potion_status.target")}:");
                ImGui.SameLine();
                var target = module.automator.PotionPrepositionTargetFateId is uint fateId && EventData.Fates.TryGetValue(fateId, out var data)
                    ? data.InternalName
                    : module.T("panel.potion_status.none");
                ImGui.TextUnformatted(target);
            });
        });
    }
}

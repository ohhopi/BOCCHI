using System;
using BOCCHI.Data;
using BOCCHI.Ui;
using Dalamud.Bindings.ImGui;

namespace BOCCHI.Modules.Automator;

public class Panel
{
    public bool Draw(AutomatorModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("automator", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        string activityName;
        try
        {
            activityName = module.automator.Activity?.GetName() ?? module.T("panel.activity.none");
        }
        catch (AccessViolationException)
        {
            return true;
        }

        string activityState;
        if (module.automator.Activity == null && module.automator.IsPotionPrepositionWindowActive)
        {
            activityState = module.T("panel.activity_state.prepositioning");
        }
        else
        {
            activityState = module.automator.Activity?.state.ToLabel() ?? module.T("panel.activity_state.none");
        }

        ImGui.SameLine();
        ImGui.TextUnformatted($"{activityName}  •  {activityState}");

        var lockActive = module.automator.IsPotionPrepositionWindowActive;
        var target = module.automator.PotionPrepositionTargetFateId is uint fateId && EventData.Fates.TryGetValue(fateId, out var data)
            ? data.InternalName
            : module.T("panel.potion_status.none");

        var lockLabel = lockActive
            ? module.T("panel.potion_status.lock_active")
            : module.T("panel.potion_status.lock_inactive");

        ImGui.TextUnformatted($"  {module.T("panel.potion_status.label")}: {lockLabel}  •  {module.T("panel.potion_status.target")}: {target}");

        return true;
    }
}

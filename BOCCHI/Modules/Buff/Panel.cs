using BOCCHI.Data;
using BOCCHI.Ui;
using Dalamud.Interface;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;

namespace BOCCHI.Modules.Buff;

public class Panel
{
    public bool Draw(BuffModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("buff", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        ImGui.SameLine();

        var isNearKnowledgeCrystal = ZoneData.IsNearKnowledgeCrystal();
        var isQueued = module.BuffManager.IsQueued();

        if (ImGuiEx.IconButton(FontAwesomeIcon.Redo, "Button##ApplyBuffs", enabled: isNearKnowledgeCrystal && !isQueued))
        {
            module.BuffManager.QueueBuffs();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(module.T("panel.button.tooltip"));
        }

        return true;
    }
}

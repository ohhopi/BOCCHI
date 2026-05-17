using BOCCHI.Ui;
using Dalamud.Interface;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;

namespace BOCCHI.Modules.Exp;

public class Panel
{
    public bool Draw(ExpModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("exp", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        ImGui.SameLine();

        if (ImGuiEx.IconButton(FontAwesomeIcon.Redo, "Reset##Exp"))
        {
            module.tracker.Reset();
        }

        ImGui.SameLine();
        ImGui.TextUnformatted($"{module.T("panel.exp.label")} {module.tracker.GetExpPerHour():F2}");

        return true;
    }
}

using BOCCHI.Ui;
using Dalamud.Bindings.ImGui;

namespace BOCCHI.Modules.StateManager;

public class Panel
{
    public bool Draw(StateManagerModule module)
    {
        if (!module.Config.ShowInMainWindow || !module.Config.ShowDebug)
        {
            return false;
        }

        PanelHeader.Section("state_manager", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        ImGui.SameLine();
        ImGui.TextUnformatted($"{module.GetStateText()}  •  Instance {module.GetInstanceKey() ?? "?"}");

        return true;
    }
}

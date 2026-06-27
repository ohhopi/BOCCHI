using BOCCHI.Data;
using BOCCHI.Ui;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.ForkedTower;

public class Panel
{
    public bool Draw(ForkedTowerModule module)
    {
        if (!module.Config.ShowInMainWindow || !ZoneData.IsInForkedTower())
        {
            return false;
        }

        PanelHeader.Section("forked_tower", "Forked Tower:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        ImGui.SameLine();
        ImGui.TextUnformatted($"ID {module.TowerRun.Hash}");
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("This is unique to you.");
        }

        return true;
    }
}

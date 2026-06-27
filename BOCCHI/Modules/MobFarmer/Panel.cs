using System.Linq;
using BOCCHI.Ui;
using Dalamud.Bindings.ImGui;
using Ocelot;

namespace BOCCHI.Modules.MobFarmer;

public class Panel
{
    public bool Draw(MobFarmerModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("mob_farmer", "Mob Farmer:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        ImGui.SameLine();
        if (ImGui.SmallButton(module.Farmer.Running ? I18N.T("generic.label.stop") : I18N.T("generic.label.start")))
        {
            module.Farmer.Toggle(module);
        }

        ImGui.SameLine();
        var notEngaged = module.Scanner.NotInCombat.Count();
        var engaged = module.Scanner.InCombat.Count();
        if (module.Farmer.Running)
        {
            ImGui.TextUnformatted($"{module.Farmer.StateMachine.State}  •  {engaged} engaged / {notEngaged} idle");
        }
        else
        {
            ImGui.TextUnformatted($"{engaged} engaged / {notEngaged} idle");
        }

        return true;
    }
}

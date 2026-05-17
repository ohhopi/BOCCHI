using BOCCHI.Ui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Fates;

public class Panel
{
    private readonly FatesPanelFateListSection fateList = new();

    private readonly FatesPanelPotionTimersSection potionTimers = new();

    private readonly FatesPanelManualTimerSection manualTimer = new();

    public bool Draw(FatesModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("fates", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        OcelotUi.Indent(() =>
        {
            if (module.Config.ShowFateListSection)
            {
                fateList.Draw(module);
                OcelotUi.VSpace();
            }

            if (module.Config.ShowPotionTimersSection)
            {
                potionTimers.Draw(module);
                OcelotUi.VSpace();
            }

            if (module.Config.ShowManualTimerSection)
            {
                manualTimer.Draw(module);
            }
        });

        return true;
    }
}

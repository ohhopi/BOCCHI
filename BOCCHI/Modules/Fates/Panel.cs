using Ocelot.Ui;

namespace BOCCHI.Modules.Fates;

public class Panel
{
    private readonly FatesPanelFateListSection fateList = new();

    private readonly FatesPanelPotionTimersSection potionTimers = new();

    private readonly FatesPanelManualTimerSection manualTimer = new();

    public void Draw(FatesModule module)
    {
        OcelotUi.Title($"{module.T("panel.title")}:");
        OcelotUi.Indent(() =>
        {
            fateList.Draw(module);
            OcelotUi.VSpace();
            potionTimers.Draw(module);
            OcelotUi.VSpace();
            manualTimer.Draw(module);
        });
    }
}

using System.Collections.Generic;
using BOCCHI.Modules.StateManager;
using Ocelot.Modules;
using Ocelot.Windows;

namespace BOCCHI.Modules.Fates;

[OcelotModule(1001, 5)]
public class FatesModule : Module
{
    public override FatesConfig Config
    {
        get => PluginConfig.FatesConfig;
    }

    public override bool IsEnabled
    {
        get => Config.IsPropertyEnabled(nameof(Config.Enabled));
    }

    public override bool ShouldUpdate
    {
        get => true;
    }

    public readonly IPotionTimerReader PotionTimers;

    private readonly PotionTimerService potionTimerService;

    public readonly FateTracker tracker;

    public Dictionary<uint, Fate> fates
    {
        get => tracker.Fates;
    }

    private readonly Panel panel = new();

    private readonly Alerter alerter;

    public FatesModule(Plugin plugin, Config config)
        : base(plugin, config)
    {
        var service = new PotionTimerService(
            new PotionTimerEngine(),
            new PotionTimerStore(config),
            () => plugin.Modules.TryGetModule<StateManagerModule>(out var states) && states != null ? states.GetInstanceKey() : null);
        potionTimerService = service;
        PotionTimers = service;
        tracker = new FateTracker(service);
        alerter = new Alerter(this);
    }

    public void ApplyManualPotionTimer(int minutesUntilSpawn, uint nextFateId)
    {
        potionTimerService.ApplyManual(minutesUntilSpawn, nextFateId);
    }

    public override void Update(UpdateContext context)
    {
        tracker.Update(context);
    }

    public override bool RenderMainUi(RenderContext context)
    {
        return panel.Draw(this);
    }

    public override void OnTerritoryChanged(uint id)
    {
        tracker.Refresh();
    }

    public override void Dispose()
    {
        base.Dispose();
        alerter.Dispose();
    }
}

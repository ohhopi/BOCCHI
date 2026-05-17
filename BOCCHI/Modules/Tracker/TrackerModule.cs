using BOCCHI.Modules.StateManager;
using Ocelot.Modules;

namespace BOCCHI.Modules.Tracker;

[OcelotModule(1100, 5)]
public class TrackerModule : Module
{
    public override TrackerConfig Config
    {
        get => PluginConfig.TrackerConfig;
    }

    public override bool ShouldInitialize
    {
        get => true;
    }

    public override bool ShouldUpdate
    {
        get => true;
    }

    public override bool IsEnabled
    {
        get => Config.IsPropertyEnabled(nameof(Config.Enabled));
    }

    public readonly TrackerRuntime Runtime;

    private readonly TrackerPanel panel = new();

    public TrackerModule(Plugin plugin, Config config) : base(plugin, config)
    {
        Runtime = new TrackerRuntime(
            config,
            () => plugin.Modules.TryGetModule<StateManagerModule>(out var states) && states != null ? states.GetInstanceKey() : null);
    }

    public override void Update(UpdateContext context)
    {
        if (!IsEnabled)
        {
            return;
        }

        Runtime.Tick();
    }

    public override void OnTerritoryChanged(uint id)
    {
        Runtime.Refresh();
    }

    public void DrawWindow()
    {
        panel.Draw(this);
    }
}

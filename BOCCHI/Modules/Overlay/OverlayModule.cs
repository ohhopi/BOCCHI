using Ocelot.Modules;

namespace BOCCHI.Modules.Overlay;

[OcelotModule(2000, int.MaxValue)]
public class OverlayModule(Plugin plugin, Config config) : Module(plugin, config)
{
    public override OverlayConfig Config
    {
        get => PluginConfig.OverlayConfig;
    }

    public override bool IsEnabled
    {
        get => Config.IsPropertyEnabled(nameof(Config.Enabled));
    }

    public override bool ShouldInitialize
    {
        get => true;
    }

    public void ToggleLock()
    {
        Config.Locked = !Config.Locked;
        PluginConfig.Save();
    }
}

using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.StateManager;

public class StateManagerConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.show_in_main_window")]
    public bool ShowInMainWindow { get; set; } = true;

    [Checkbox] public bool ShowDebug { get; set; } = false;
}

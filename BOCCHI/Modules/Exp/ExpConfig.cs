using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.Exp;

public class ExpConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.enabled")]
    public bool Enabled { get; set; } = true;

    [Checkbox]
    [Label("generic.label.show_in_main_window")]
    public bool ShowInMainWindow { get; set; } = true;
}

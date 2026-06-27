using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.Currency;

public class CurrencyConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.enabled")]
    public bool Enabled { get; set; } = true;

    [Checkbox]
    [Label("generic.label.show_in_main_window")]
    public bool ShowInMainWindow { get; set; } = true;
}

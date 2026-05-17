using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.Overlay;

public class OverlayConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.enabled")]
    public bool Enabled { get; set; } = false;

    [Checkbox]
    [Label("modules.overlay.config.locked.label")]
    [Tooltip("locked")]
    public bool Locked { get; set; } = false;

    [Checkbox]
    [Label("modules.overlay.config.transparent.label")]
    [Tooltip("transparent")]
    public bool TransparentBackground { get; set; } = true;

    [Checkbox]
    [Label("modules.overlay.config.show_potions.label")]
    public bool ShowPotionsCard { get; set; } = true;

    [Checkbox]
    [Label("modules.overlay.config.show_next_encounter.label")]
    public bool ShowNextEncounterCard { get; set; } = true;

    [Checkbox]
    [Label("modules.overlay.config.show_currency.label")]
    public bool ShowCurrencyCard { get; set; } = false;

    [Checkbox]
    [Label("modules.overlay.config.show_treasure.label")]
    public bool ShowTreasureCard { get; set; } = false;

    [Checkbox]
    [Label("modules.overlay.config.show_carrots.label")]
    public bool ShowCarrotsCard { get; set; } = false;

    [Checkbox]
    [Label("modules.overlay.config.show_state_activity.label")]
    public bool ShowStateActivityCard { get; set; } = false;

    [Checkbox]
    [Label("modules.overlay.config.show_buff.label")]
    public bool ShowBuffCard { get; set; } = false;
}

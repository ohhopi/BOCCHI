using System;
using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.Fates;

public class FatesConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.enabled")]
    public bool Enabled { get; set; } = true;

    [Checkbox]
    [Label("generic.label.show_in_main_window")]
    public bool ShowInMainWindow { get; set; } = true;

    [Checkbox]
    [Label("modules.fates.config.show_potion_timers.label")]
    public bool ShowPotionTimersSection { get; set; } = true;

    [Checkbox]
    [Label("modules.fates.config.show_manual_timer.label")]
    public bool ShowManualTimerSection { get; set; } = true;

    [Checkbox]
    [Label("modules.fates.config.show_fate_list.label")]
    public bool ShowFateListSection { get; set; } = true;

    [Checkbox] public bool LogSpawn { get; set; } = false;

    [Checkbox] public bool AlertAll { get; set; } = false;

    [Checkbox] public bool AlertAzurite { get; set; } = false;

    [Checkbox] public bool AlertVerdigris { get; set; } = false;

    [Checkbox] public bool AlertMalachite { get; set; } = false;

    [Checkbox] public bool AlertRealgar { get; set; } = false;

    [Checkbox] public bool AlertCaputMortuum { get; set; } = false;

    [Checkbox] public bool AlertOrpiment { get; set; } = false;

    // Manual potion timer (UI lives in FatesPanelManualTimerSection)
    public int ManualMinutesUntilNextPotionSpawn { get; set; } = 0;

    public int AppliedManualMinutesUntilNextPotionSpawn { get; set; } = 0;

    public long ManualPotionTimerAppliedAtUnix { get; set; } = 0;

    public uint ManualNextPotionFateId { get; set; } = PotionTimerIds.PersistentPotsFateId;

    public int EffectiveAppliedManualMinutesUntilNextPotionSpawn
    {
        get => Math.Clamp(AppliedManualMinutesUntilNextPotionSpawn, 0, 60);
    }

    public int EffectiveManualMinutesUntilNextPotionSpawn
    {
        get => Math.Clamp(ManualMinutesUntilNextPotionSpawn, 0, 60);
    }
}

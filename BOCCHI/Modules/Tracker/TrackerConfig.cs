using System;
using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.Tracker;

public class TrackerConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.enabled")]
    public bool Enabled { get; set; } = true;

    [IntRange(1, 30)]
    public int ObjectStaleSeconds { get; set; } = 3;

    public int EffectiveObjectStaleSeconds
    {
        get => Math.Clamp(ObjectStaleSeconds, 1, 30);
    }

    [Checkbox]
    [Label("modules.tracker.config.show_forked_tower_card.label")]
    public bool ShowForkedTowerCard { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_pot_fate_card.label")]
    public bool ShowPotFateCard { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_encounter_history.label")]
    public bool ShowEncounterHistory { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_fate_history.label")]
    public bool ShowFateHistory { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_freelancer_counts.label")]
    public bool ShowFreelancerCounts { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_active_chests.label")]
    public bool ShowActiveChests { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_active_carrots.label")]
    public bool ShowActiveCarrots { get; set; } = true;

    [Checkbox]
    [Label("modules.tracker.config.show_spawn_prediction_column.label")]
    public bool ShowSpawnPredictionColumn { get; set; } = false;
}

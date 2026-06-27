using System;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Fates;

public class FatesPanelPotionTimersSection
{
    public void Draw(FatesModule module)
    {
        OcelotUi.Title($"{module.T("panel.potion_timers.label")}:");
        OcelotUi.Indent(() =>
        {
            var hasPersistent = module.PotionTimers.TryGetPersistentPotsPrediction(out var persistentEta, out var persistentSpawn, out var persistentSource);
            var hasPleading = module.PotionTimers.TryGetPleadingPotsPrediction(out var pleadingEta, out var pleadingSpawn, out var pleadingSource);

            OcelotUi.Title($"{module.T("panel.potion_timers.persistent")}:");
            ImGui.SameLine();
            ImGui.TextUnformatted(GetPredictionLine(module, hasPersistent, persistentEta, persistentSpawn));

            OcelotUi.Title($"{module.T("panel.potion_timers.pleading")}:");
            ImGui.SameLine();
            ImGui.TextUnformatted(GetPredictionLine(module, hasPleading, pleadingEta, pleadingSpawn));

            OcelotUi.Title($"{module.T("panel.potion_timers.source")}:");
            ImGui.SameLine();
            ImGui.TextUnformatted(GetSourceLabel(module, hasPersistent, persistentSource, hasPleading, pleadingSource));
        });
    }

    private static string GetPredictionLine(FatesModule module, bool hasValue, TimeSpan eta, DateTimeOffset spawnAt)
    {
        if (!hasValue)
        {
            return module.T("panel.potion_timers.unknown");
        }

        var totalMinutes = Math.Max(0, (int)Math.Ceiling(eta.TotalMinutes));
        return $"{totalMinutes}m (at {spawnAt.LocalDateTime:HH:mm})";
    }

    private static string GetSourceLabel(FatesModule module, bool hasPersistent, PotionTimerSource persistentSource, bool hasPleading, PotionTimerSource pleadingSource)
    {
        if (!hasPersistent && !hasPleading)
        {
            return module.T("panel.potion_timers.source_unknown");
        }

        if ((hasPersistent && persistentSource == PotionTimerSource.Observed) || (hasPleading && pleadingSource == PotionTimerSource.Observed))
        {
            return module.T("panel.potion_timers.source_observed");
        }

        if ((hasPersistent && persistentSource == PotionTimerSource.Manual) || (hasPleading && pleadingSource == PotionTimerSource.Manual))
        {
            return module.T("panel.potion_timers.source_manual");
        }

        return module.T("panel.potion_timers.source_unknown");
    }
}

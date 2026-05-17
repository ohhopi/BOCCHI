using System;
using System.Linq;
using BOCCHI.Data;
using BOCCHI.Modules.Tracker;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class NextEncounterCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "next_encounter";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowNextEncounterCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowNextEncounterCard = false;
    }

    protected override void DrawCard()
    {
        if (!Plugin.Modules.TryGetModule<TrackerModule>(out var tracker) || tracker == null)
        {
            ImGui.TextUnformatted(I18N.T("modules.overlay.cards.unavailable"));
            return;
        }

        var next = TrackerCriticalEncounterDefinitions.All
            .Where(d => d.Id != 48 && tracker.Runtime.HasSeenCriticalEncounter(d.Id))
            .Select(d => new
            {
                Def = d,
                Got = tracker.Runtime.TryGetCriticalEncounterNextSpawn(d.Id, out var eta, out _),
                Eta = (TimeSpan?)null,
            })
            .Select(x =>
            {
                if (!x.Got) return x;
                tracker.Runtime.TryGetCriticalEncounterNextSpawn(x.Def.Id, out var eta, out _);
                return new { x.Def, x.Got, Eta = (TimeSpan?)eta };
            })
            .Where(x => x.Eta.HasValue)
            .OrderBy(x => x.Eta!.Value)
            .FirstOrDefault();

        if (next == null)
        {
            ImGui.TextUnformatted("Next CE: -");
            return;
        }

        var name = EventData.CriticalEncounters.TryGetValue(next.Def.Id, out var data)
            ? data.InternalName
            : next.Def.Id.ToString();

        ImGui.TextUnformatted($"Next CE: {name} {FormatCountdown(next.Eta!.Value)}");
    }

    private static string FormatCountdown(TimeSpan value)
    {
        if (value <= TimeSpan.Zero) return "READY";
        if (value.TotalHours >= 1) return $"{(int)value.TotalHours:D2}:{value.Minutes:D2}:{value.Seconds:D2}";
        return $"{value.Minutes:D2}:{value.Seconds:D2}";
    }
}

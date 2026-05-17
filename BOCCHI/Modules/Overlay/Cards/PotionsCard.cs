using System;
using BOCCHI.Modules.Fates;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class PotionsCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "potions";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowPotionsCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowPotionsCard = false;
    }

    protected override void DrawCard()
    {
        if (!Plugin.Modules.TryGetModule<FatesModule>(out var fates) || fates == null)
        {
            ImGui.TextUnformatted(I18N.T("modules.overlay.cards.unavailable"));
            return;
        }

        var hasPersistent = fates.PotionTimers.TryGetPersistentPotsPrediction(out var persistentEta, out _, out _);
        var hasPleading = fates.PotionTimers.TryGetPleadingPotsPrediction(out var pleadingEta, out _, out _);

        string targetLabel;
        TimeSpan targetEta;
        if (hasPersistent && hasPleading)
        {
            if (persistentEta <= pleadingEta)
            {
                targetLabel = "Persistent";
                targetEta = persistentEta;
            }
            else
            {
                targetLabel = "Pleading";
                targetEta = pleadingEta;
            }
        }
        else if (hasPersistent)
        {
            targetLabel = "Persistent";
            targetEta = persistentEta;
        }
        else if (hasPleading)
        {
            targetLabel = "Pleading";
            targetEta = pleadingEta;
        }
        else
        {
            ImGui.TextUnformatted("Pot: -");
            return;
        }

        ImGui.TextUnformatted($"Pot: {targetLabel} {FormatCountdown(targetEta)}  •  PP {FormatMinutes(hasPersistent, persistentEta)}  •  PlP {FormatMinutes(hasPleading, pleadingEta)}");
    }

    private static string FormatMinutes(bool hasValue, TimeSpan eta)
    {
        if (!hasValue) return "-";
        var totalMinutes = Math.Max(0, (int)Math.Ceiling(eta.TotalMinutes));
        return $"{totalMinutes}m";
    }

    private static string FormatCountdown(TimeSpan value)
    {
        if (value <= TimeSpan.Zero) return "READY";
        if (value.TotalHours >= 1) return $"{(int)value.TotalHours:D2}:{value.Minutes:D2}:{value.Seconds:D2}";
        return $"{value.Minutes:D2}:{value.Seconds:D2}";
    }
}

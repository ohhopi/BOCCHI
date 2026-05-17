using BOCCHI.Modules.Currency;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class CurrencyCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "currency";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowCurrencyCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowCurrencyCard = false;
    }

    protected override void DrawCard()
    {
        if (!Plugin.Modules.TryGetModule<CurrencyModule>(out var currency) || currency == null)
        {
            ImGui.TextUnformatted(I18N.T("modules.overlay.cards.unavailable"));
            return;
        }

        var silver = currency.Tracker.GetSilverPerHour();
        var gold = currency.Tracker.GetGoldPerHour();
        ImGui.TextUnformatted($"S {silver:F0}/h  •  G {gold:F0}/h");
    }
}

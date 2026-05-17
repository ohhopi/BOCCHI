using System.Linq;
using System.Numerics;
using BOCCHI.Modules.Treasure;
using Dalamud.Bindings.ImGui;
using ECommons.GameHelpers;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class TreasureCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "treasure";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowTreasureCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowTreasureCard = false;
    }

    protected override void DrawCard()
    {
        if (!Plugin.Modules.TryGetModule<TreasureModule>(out var treasure) || treasure == null)
        {
            ImGui.TextUnformatted(I18N.T("modules.overlay.cards.unavailable"));
            return;
        }

        var nearby = treasure.Treasures
            .Where(t => t.IsValid())
            .Select(t => Vector3.Distance(Player.Position, t.GetPosition()))
            .OrderBy(d => d)
            .FirstOrDefault();

        var counts = treasure.Tracker.CountInitialised
            ? $"{treasure.Tracker.BronzeChests}B · {treasure.Tracker.SilverChests}S"
            : "—";

        if (nearby > 0)
        {
            ImGui.TextUnformatted($"Treasure: {counts} · {nearby:F0}m");
        }
        else
        {
            ImGui.TextUnformatted($"Treasure: {counts}");
        }
    }
}

using System.Linq;
using System.Numerics;
using BOCCHI.Modules.Carrots;
using Dalamud.Bindings.ImGui;
using ECommons.GameHelpers;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class CarrotsCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "carrots";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowCarrotsCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowCarrotsCard = false;
    }

    protected override void DrawCard()
    {
        if (!Plugin.Modules.TryGetModule<CarrotsModule>(out var carrots) || carrots == null)
        {
            ImGui.TextUnformatted(I18N.T("modules.overlay.cards.unavailable"));
            return;
        }

        var active = carrots.carrots.Where(c => c.IsValid()).ToList();
        if (active.Count == 0)
        {
            ImGui.TextUnformatted("Carrots: 0");
            return;
        }

        var nearest = active.Min(c => Vector3.Distance(Player.Position, c.GetPosition()));
        ImGui.TextUnformatted($"Carrots: {active.Count} · {nearest:F0}m");
    }
}

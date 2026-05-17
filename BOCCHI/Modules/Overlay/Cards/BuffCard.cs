using BOCCHI.Data;
using BOCCHI.Modules.Buff;
using Dalamud.Interface;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class BuffCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "buff";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowBuffCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowBuffCard = false;
    }

    protected override void DrawCard()
    {
        if (!Plugin.Modules.TryGetModule<BuffModule>(out var buff) || buff == null)
        {
            ImGui.TextUnformatted(I18N.T("modules.overlay.cards.unavailable"));
            return;
        }

        var near = ZoneData.IsNearKnowledgeCrystal();
        var queued = buff.BuffManager.IsQueued();
        if (ImGuiEx.IconButton(FontAwesomeIcon.Redo, "Buff##overlay", enabled: near && !queued))
        {
            buff.BuffManager.QueueBuffs();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(buff.T("panel.button.tooltip"));
        }
    }
}

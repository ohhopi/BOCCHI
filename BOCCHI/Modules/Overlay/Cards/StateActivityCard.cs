using System;
using BOCCHI.Modules.Automator;
using BOCCHI.Modules.StateManager;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

[OcelotWindow]
public class StateActivityCard(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : CardWindow(plugin, config)
{
    public override string CardId => "state_activity";

    public override bool IsCardEnabled()
    {
        return OverlayConfig.ShowStateActivityCard;
    }

    public override void HideCard()
    {
        OverlayConfig.ShowStateActivityCard = false;
    }

    protected override void DrawCard()
    {
        var state = "—";
        if (Plugin.Modules.TryGetModule<StateManagerModule>(out var sm) && sm != null)
        {
            state = sm.GetStateText();
        }

        var activity = "—";
        if (Plugin.Modules.TryGetModule<AutomatorModule>(out var am) && am != null)
        {
            try
            {
                activity = am.automator.Activity?.GetName() ?? "Idle";
            }
            catch (AccessViolationException)
            {
                activity = "—";
            }
        }

        ImGui.TextUnformatted($"{state}  •  {activity}");
    }
}

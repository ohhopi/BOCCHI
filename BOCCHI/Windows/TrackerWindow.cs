using System.Numerics;
using BOCCHI.Data;
using BOCCHI.Modules.Automator;
using BOCCHI.Modules.Tracker;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Windows;

[OcelotWindow]
public class TrackerWindow(Plugin primaryPlugin, Config config) : OcelotWindow(primaryPlugin, config)
{
    public override void PostInitialize()
    {
        base.PostInitialize();

        TitleBarButtons.Add(new TitleBarButton
        {
            Click = (m) =>
            {
                if (m != ImGuiMouseButton.Left)
                {
                    return;
                }

                Plugin.Modules.GetModule<AutomatorModule>().DisableIllegalMode();
            },
            Icon = FontAwesomeIcon.Stop,
            IconOffset = new Vector2(2, 2),
            ShowTooltip = () => ImGui.SetTooltip(I18N.T("windows.main.buttons.emergency_stop")),
        });
    }

    protected override void Render(RenderContext context)
    {
        if (!ZoneData.IsInOccultCrescent())
        {
            ImGui.TextUnformatted(I18N.T("generic.label.not_in_zone"));
            return;
        }

        if (!Plugin.Modules.TryGetModule<TrackerModule>(out var module) || module == null)
        {
            return;
        }

        if (!module.IsEnabled)
        {
            ImGui.TextUnformatted(module.T("window.disabled"));
            return;
        }

        module.DrawWindow();
    }

    protected override string GetWindowName()
    {
        if (!Plugin.Modules.TryGetModule<TrackerModule>(out var module) || module == null)
        {
            return I18N.T("modules.tracker.window.title");
        }

        return module.T("window.title");
    }
}

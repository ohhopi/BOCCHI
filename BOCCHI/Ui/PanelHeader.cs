using System;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Ui;

namespace BOCCHI.Ui;

public static class PanelHeader
{
    public static void Section(string sectionId, string title, Action onHide)
    {
        OcelotUi.Title(title);

        var popupId = $"##panel_ctx_{sectionId}";
        if (ImGui.BeginPopupContextItem(popupId))
        {
            if (ImGui.Selectable(I18N.T("generic.panel.hide_section")))
            {
                onHide();
            }

            ImGui.EndPopup();
        }
    }
}

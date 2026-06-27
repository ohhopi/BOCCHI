using BOCCHI.Ui;
using Dalamud.Interface;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Currency;

public class Panel
{
    public bool Draw(CurrencyModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("currency", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        OcelotUi.Indent(() =>
        {
            if (!ImGui.BeginTable("CurrencyData##OCH", 3, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoPadOuterX))
            {
                return;
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            if (ImGuiEx.IconButton(FontAwesomeIcon.Redo, "Reset##Silver"))
            {
                module.Tracker.ResetSilver();
            }
            ImGui.TableNextColumn();
            OcelotUi.Title(module.T("panel.silver.label"));
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(module.Tracker.GetSilverPerHour().ToString("F2"));

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            if (ImGuiEx.IconButton(FontAwesomeIcon.Redo, "Reset##Gold"))
            {
                module.Tracker.ResetGold();
            }
            ImGui.TableNextColumn();
            OcelotUi.Title(module.T("panel.gold.label"));
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(module.Tracker.GetGoldPerHour().ToString("F2"));

            ImGui.EndTable();
        });

        return true;
    }
}

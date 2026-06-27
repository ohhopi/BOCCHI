using System.Numerics;
using BOCCHI.Ui;
using ECommons.GameHelpers;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Carrots;

public class Panel
{
    public bool Draw(CarrotsModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("carrots", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        var validCarrots = 0;
        foreach (var c in module.carrots)
        {
            if (c.IsValid())
            {
                validCarrots++;
            }
        }

        ImGui.SameLine();
        ImGui.TextUnformatted(validCarrots == 0
            ? module.T("panel.none")
            : $"{validCarrots} nearby");

        if (module.Config.ShouldEnableCarrotHunt && module.Hunter != null)
        {
            ImGui.SameLine();
            module.Hunter.DrawCompactToggle("carrots");
        }

        if (validCarrots == 0)
        {
            return true;
        }

        OcelotUi.Indent(() =>
        {
            if (!ImGui.BeginTable("CarrotList##OCH", 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg | ImGuiTableFlags.NoPadOuterX))
            {
                return;
            }

            ImGui.TableSetupColumn("Coords", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Dist", ImGuiTableColumnFlags.WidthFixed, 60f);

            foreach (var carrot in module.carrots)
            {
                if (!carrot.IsValid())
                {
                    continue;
                }

                var pos = carrot.GetPosition();
                ImGui.TableNextRow();

                ImGui.TableNextColumn();
                ImGui.TextUnformatted($"({pos.X:F1}, {pos.Y:F1}, {pos.Z:F1})");

                ImGui.TableNextColumn();
                ImGui.TextUnformatted($"{Vector3.Distance(Player.Position, pos):F0}m");
            }

            ImGui.EndTable();
        });

        return true;
    }
}

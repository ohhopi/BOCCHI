using System.Numerics;
using BOCCHI.Ui;
using ECommons.GameHelpers;
using Dalamud.Bindings.ImGui;
using Ocelot.Ui;

namespace BOCCHI.Modules.Treasure;

public class Panel
{
    public bool Draw(TreasureModule module)
    {
        if (!module.Config.ShowInMainWindow)
        {
            return false;
        }

        PanelHeader.Section("treasure", $"{module.T("panel.title")}:", () =>
        {
            module.Config.ShowInMainWindow = false;
            module.PluginConfig.Save();
        });

        DrawInlineCounts(module);

        if (module.Config.ShouldEnableTreasureHunt && module.Hunter != null)
        {
            ImGui.SameLine();
            module.Hunter.DrawCompactToggle("treasure");
        }

        var hasTreasure = false;
        foreach (var t in module.Treasures)
        {
            if (t.IsValid())
            {
                hasTreasure = true;
                break;
            }
        }

        if (!hasTreasure)
        {
            return true;
        }

        OcelotUi.Indent(() => DrawTreasureTable(module));
        return true;
    }

    private static void DrawInlineCounts(TreasureModule module)
    {
        ImGui.SameLine();

        if (!module.Tracker.CountInitialised)
        {
            ImGui.TextUnformatted(module.T("panel.none"));
            return;
        }

        var bronzePct = module.Config.ShowPercentageActiveTreasureCount
            ? $" ({module.Tracker.BronzeChests / 30f * 100f:F0}%)"
            : "";
        var silverPct = module.Config.ShowPercentageActiveTreasureCount
            ? $" ({module.Tracker.SilverChests / 8f * 100f:F0}%)"
            : "";
        ImGui.TextUnformatted($"{module.Tracker.BronzeChests}/30 B{bronzePct}  •  {module.Tracker.SilverChests}/8 S{silverPct}");
    }

    private static void DrawTreasureTable(TreasureModule module)
    {
        if (!ImGui.BeginTable("TreasureList##OCH", 3, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg | ImGuiTableFlags.NoPadOuterX))
        {
            return;
        }

        ImGui.TableSetupColumn("Type", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Coords", ImGuiTableColumnFlags.WidthFixed, 150f);
        ImGui.TableSetupColumn("Dist", ImGuiTableColumnFlags.WidthFixed, 60f);

        foreach (var treasure in module.Treasures)
        {
            if (!treasure.IsValid())
            {
                continue;
            }

            var pos = treasure.GetPosition();
            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            ImGui.TextUnformatted(treasure.GetName());

            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"({pos.X:F1}, {pos.Y:F1}, {pos.Z:F1})");

            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{Vector3.Distance(Player.Position, pos):F0}m");
        }

        ImGui.EndTable();
    }
}

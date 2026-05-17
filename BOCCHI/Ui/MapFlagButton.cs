using System.Numerics;
using Dalamud.Interface;
using ECommons.DalamudServices;
using ECommons.ImGuiMethods;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Dalamud.Bindings.ImGui;

namespace BOCCHI.Ui;

public static class MapFlagButton
{
    public static unsafe void Draw(Vector3 destination, string name, string id)
    {
        if (ImGuiEx.IconButton(FontAwesomeIcon.Flag, $"Flag##{id}"))
        {
            var map = AgentMap.Instance();
            if (map != null)
            {
                map->FlagMarkerCount = 0;
                map->SetFlagMapMarker(Svc.ClientState.TerritoryType, Svc.ClientState.MapId, destination);
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip($"Flag {name} on map");
        }
    }
}

using System.Numerics;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace BOCCHI.Ui;

public static class MapCoord
{
    public static Vector2 WorldToMap(Vector3 world, uint mapId)
    {
        if (!Svc.Data.GetExcelSheet<Map>().TryGetRow(mapId, out var map))
        {
            return new Vector2(world.X, world.Z);
        }

        var scale = map.SizeFactor / 100f;
        var x = ConvertCoord(world.X, scale, map.OffsetX);
        var y = ConvertCoord(world.Z, scale, map.OffsetY);
        return new Vector2(x, y);
    }

    public static string FormatWorldAsMap(Vector3 world, uint mapId)
    {
        var coord = WorldToMap(world, mapId);
        return $"X: {coord.X:F1}  Y: {coord.Y:F1}";
    }

    private static float ConvertCoord(float value, float scale, short offset)
    {
        var offsetAdjusted = (value + offset) * scale;
        return 41f / scale * ((offsetAdjusted + 1024f) / 2048f) + 1f;
    }
}

using System;
using System.Numerics;
using BOCCHI.Data;
using BOCCHI.Enums;
using Dalamud.Game.ClientState.Fates;
using ECommons.DalamudServices;
using Ocelot.Modules;
using LuminaFate = Lumina.Excel.Sheets.Fate;

namespace BOCCHI.Modules.Fates;

public class Fate(IFate fate)
{
    public readonly EventData Data = EventData.Fates[fate.FateId];

    // Resolved once at construction from the Lumina sheet (a freed IFate pointer would
    // AVE during the SeString scan, and .NET 10 treats that as a CSE that escapes
    // catch (AccessViolationException)).
    public readonly string Name = ResolveName(fate);

    private static string ResolveName(IFate fate)
    {
        return Svc.Data.GetExcelSheet<LuminaFate>().TryGetRow(fate.FateId, out var row)
            ? row.Name.ToString()
            : EventData.Fates[fate.FateId].InternalName;
    }

    public uint Id
    {
        get
        {
            try
            {
                return fate.FateId;
            }
            catch (AccessViolationException)
            {
                return 0;
            }
        }
    }

    public float Radius
    {
        get
        {
            try
            {
                return Data.Radius ?? fate.Radius;
            }
            catch (AccessViolationException)
            {
                return 0f;
            }
        }
    }

    public Vector3 StartPosition
    {
        get
        {
            try
            {
                return Data.StartPosition ?? fate.Position;
            }
            catch (AccessViolationException)
            {
                return Vector3.Zero;
            }
        }
    }

    public readonly EventProgress Progress = new();

    public byte CurrentProgress
    {
        get
        {
            try
            {
                return fate.Progress;
            }
            catch (AccessViolationException)
            {
                return 100;
            }
        }
    }

    public void Update(UpdateContext context)
    {
        if (CurrentProgress <= 0)
        {
            return;
        }

        if (Progress.Count == 0 || Progress.Latest != CurrentProgress)
        {
            Progress.Add(CurrentProgress);
        }
    }

    public bool IsPotFate()
    {
        return Data.Note == MonsterNote.PersistentPots;
    }

    public Aethernet GetAethernet()
    {
        return Data.Aethernet ?? ZoneData.GetClosestAethernetShard(StartPosition);
    }
}

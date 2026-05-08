using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BOCCHI.Data;
using BOCCHI.Enums;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Objects.Enums;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace BOCCHI.Modules.Treasure;

public class TreasureTracker : IDisposable
{
    public List<Treasure> Treasures { get; private set; } = [];

    public bool CountInitialised { get; private set; } = false;

    public int BronzeChests { get; private set; } = 0;

    public int SilverChests { get; private set; } = 0;

    private readonly TimeSpan ParseWideTextCooldown = TimeSpan.FromSeconds(5);

    private DateTime LastParseWideText = DateTime.MinValue;

    private readonly TreasureConfig treasureConfig;

    private readonly Config pluginConfig;

    public TreasureTracker(Config pluginConfig)
    {
        this.pluginConfig = pluginConfig;
        treasureConfig = pluginConfig.TreasureConfig;

        CountInitialised = treasureConfig.TreasureSightCountInitialised;
        BronzeChests = Math.Clamp(treasureConfig.TreasureSightBronzeChests, 0, 30);
        SilverChests = Math.Clamp(treasureConfig.TreasureSightSilverChests, 0, 8);

        Svc.AddonLifecycle.RegisterListener(AddonEvent.PostDraw, "_WideText", OnWideTextPostDraw);
    }

    public void Tick(Plugin plugin)
    {
        var treasures = Svc.Objects
            .Where(o => o is { ObjectKind: ObjectKind.Treasure })
            .ToDictionary(o => o.BaseId, o => o);

        var knownIds = Treasures.Select(t => t.Id).ToHashSet();

        // Removed
        for (var i = Treasures.Count - 1; i >= 0; i--)
        {
            var treasure = Treasures[i];
            if (!treasures.ContainsKey(treasure.Id) || !treasure.IsValid())
            {
                Treasures.RemoveAt(i);
            }
        }

        // Added
        foreach (var (objectId, obj) in treasures)
        {
            if (knownIds.Contains(objectId))
            {
                continue;
            }

            var treasure = new Treasure(obj);
            if (treasure.IsValid())
            {
                Treasures.Add(treasure);
            }
        }

        Treasures = Treasures.OrderBy(t => Player.DistanceTo(t.GetPosition())).ToList();

        var hasCountChanges = false;
        foreach (var treasure in Treasures)
        {
            if (treasure.CheckOpened())
            {
                if (treasure.GetTreasureType() == TreasureType.Bronze)
                {
                    var next = Math.Max(0, BronzeChests - 1);
                    hasCountChanges |= next != BronzeChests;
                    BronzeChests = next;
                }
                else if (treasure.GetTreasureType() == TreasureType.Silver)
                {
                    var next = Math.Max(0, SilverChests - 1);
                    hasCountChanges |= next != SilverChests;
                    SilverChests = next;
                }
            }
        }

        if (hasCountChanges)
        {
            PersistCounts();
        }
    }

    private unsafe void OnWideTextPostDraw(AddonEvent type, AddonArgs args)
    {
        if (!ZoneData.IsInOccultCrescent())
        {
            return;
        }

        var addon = (AtkUnitBase*)args.Addon.Address;
        if (!addon->IsVisible)
        {
            return;
        }

        var timeSinceLast = DateTime.Now - LastParseWideText;
        if (timeSinceLast < ParseWideTextCooldown)
        {
            return;
        }

        LastParseWideText = DateTime.Now;

        var text = addon->GetNodeById(3)->GetAsAtkTextNode()->NodeText.ToString();
        TryParseTreasureSightCounts(text);
    }

    public bool TryParseTreasureSightCounts(string text)
    {
        if (!ZoneData.IsInOccultCrescent() || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var pattern = LogMessageHelper.GetLogMessagePattern(10965);
        var match = Regex.Match(text, pattern);
        if (!match.Success)
        {
            return false;
        }

        if (!int.TryParse(match.Groups["silver"].Value, out var silver))
        {
            return false;
        }

        if (!int.TryParse(match.Groups["bronze"].Value, out var bronze))
        {
            return false;
        }

        SetCounts(silver, bronze);
        return true;
    }

    private void SetCounts(int silver, int bronze)
    {
        SilverChests = Math.Clamp(silver, 0, 8);
        BronzeChests = Math.Clamp(bronze, 0, 30);
        CountInitialised = true;
        PersistCounts();
    }

    private void PersistCounts()
    {
        var hasChanges = false;

        if (treasureConfig.TreasureSightCountInitialised != CountInitialised)
        {
            treasureConfig.TreasureSightCountInitialised = CountInitialised;
            hasChanges = true;
        }

        if (treasureConfig.TreasureSightBronzeChests != BronzeChests)
        {
            treasureConfig.TreasureSightBronzeChests = BronzeChests;
            hasChanges = true;
        }

        if (treasureConfig.TreasureSightSilverChests != SilverChests)
        {
            treasureConfig.TreasureSightSilverChests = SilverChests;
            hasChanges = true;
        }

        if (hasChanges)
        {
            pluginConfig.Save();
        }
    }

    public void Dispose()
    {
        Svc.AddonLifecycle.UnregisterListener(AddonEvent.PostDraw, "_WideText", OnWideTextPostDraw);
    }
}

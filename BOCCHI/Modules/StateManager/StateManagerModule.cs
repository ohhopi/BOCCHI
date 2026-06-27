using System;
using Dalamud.Hooking;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game.Network;
using Lumina.Excel.Sheets;
using Ocelot.Modules;
using Ocelot.Windows;

namespace BOCCHI.Modules.StateManager;

[OcelotModule(6, -1)]
public class StateManagerModule : Module
{
    public const long PersistedStateTtlSeconds = 6 * 60 * 60;

    public override StateManagerConfig Config
    {
        get => PluginConfig.StateManagerConfig;
    }

    private readonly Panel panel = new();

    private readonly StateMachine StateMachine;

    private const string ZoneInitSig = "4C 8B DC 55 56 41 56 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 ?? ?? ?? ?? 41 0F B6 F0";

    private unsafe delegate void HandleZoneInitPacketDelegate(uint entityId, ZoneInitPacket* packet, byte a3);

    private Hook<HandleZoneInitPacketDelegate>? zoneInitHook;

    public ushort LastZoneServerId { get; private set; }

    public ushort LastZoneInstance { get; private set; }

    public ushort LastZoneTerritoryId { get; private set; }

    public event Action<StateManagerModule>? OnEnterIdle
    {
        add => StateMachine.Handlers[State.Idle].OnEnter += value;
        remove => StateMachine.Handlers[State.Idle].OnEnter -= value;
    }

    public event Action<StateManagerModule>? OnExitIdle
    {
        add => StateMachine.Handlers[State.Idle].OnExit += value;
        remove => StateMachine.Handlers[State.Idle].OnExit -= value;
    }

    public event Action<StateManagerModule>? OnEnterInCombat
    {
        add => StateMachine.Handlers[State.InCombat].OnEnter += value;
        remove => StateMachine.Handlers[State.InCombat].OnEnter -= value;
    }

    public event Action<StateManagerModule>? OnExitInCombat
    {
        add => StateMachine.Handlers[State.InCombat].OnExit += value;
        remove => StateMachine.Handlers[State.InCombat].OnExit -= value;
    }

    public event Action<StateManagerModule>? OnEnterInFate
    {
        add => StateMachine.Handlers[State.InFate].OnEnter += value;
        remove => StateMachine.Handlers[State.InFate].OnEnter -= value;
    }

    public event Action<StateManagerModule>? OnExitInFate
    {
        add => StateMachine.Handlers[State.InFate].OnExit += value;
        remove => StateMachine.Handlers[State.InFate].OnExit -= value;
    }

    public event Action<StateManagerModule>? OnEnterInCriticalEncounter
    {
        add => StateMachine.Handlers[State.InCriticalEncounter].OnEnter += value;
        remove => StateMachine.Handlers[State.InCriticalEncounter].OnEnter -= value;
    }

    public event Action<StateManagerModule>? OnExitInCriticalEncounter
    {
        add => StateMachine.Handlers[State.InCriticalEncounter].OnExit += value;
        remove => StateMachine.Handlers[State.InCriticalEncounter].OnExit -= value;
    }

    public StateManagerModule(Plugin plugin, Config config)
        : base(plugin, config)
    {
        StateMachine = new StateMachine(State.Idle, this);
    }

    public override unsafe void PostInitialize()
    {
        try
        {
            zoneInitHook = Svc.Hook.HookFromSignature<HandleZoneInitPacketDelegate>(ZoneInitSig, OnZoneInit);
            zoneInitHook.Enable();
        }
        catch (Exception ex)
        {
            Svc.Log.Error($"[StateManager] zone init hook install failed: {ex.Message}");
        }

        TryRestorePersistedInstance();
    }

    private void TryRestorePersistedInstance()
    {
        var serverId = Config.PersistedInstanceServerId;
        if (serverId == 0)
        {
            return;
        }

        var updatedAt = Config.PersistedInstanceUpdatedAtUnix;
        if (updatedAt == 0 || DateTimeOffset.UtcNow.ToUnixTimeSeconds() - updatedAt > PersistedStateTtlSeconds)
        {
            return;
        }

        var territoryId = Config.PersistedInstanceTerritoryId;
        if (!Config.DebugRestoreLastInstance && Svc.ClientState.TerritoryType != territoryId)
        {
            return;
        }

        LastZoneServerId = serverId;
        LastZoneInstance = Config.PersistedInstanceInstance;
        LastZoneTerritoryId = territoryId;
    }

    public override void Dispose()
    {
        zoneInitHook?.Dispose();
        base.Dispose();
    }

    private unsafe void OnZoneInit(uint entityId, ZoneInitPacket* packet, byte a3)
    {
        try
        {
            LastZoneServerId = packet->ServerId;
            LastZoneInstance = packet->Instance;
            LastZoneTerritoryId = packet->TerritoryTypeId;

            Config.PersistedInstanceTerritoryId = LastZoneTerritoryId;
            Config.PersistedInstanceServerId = LastZoneServerId;
            Config.PersistedInstanceInstance = LastZoneInstance;
            Config.PersistedInstanceUpdatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PluginConfig.Save();
        }
        catch (Exception ex)
        {
            Svc.Log.Debug($"[StateManager] zone init capture failed: {ex.Message}");
        }

        zoneInitHook!.Original(entityId, packet, a3);
    }

    public override void Update(UpdateContext context)
    {
        StateMachine.Update();
    }

    public override bool RenderMainUi(RenderContext context)
    {
        return panel.Draw(this);
    }

    public State GetState()
    {
        return StateMachine.State;
    }

    public string GetStateText()
    {
        return GetState().ToString();
    }

    public uint? GetDataCenterId()
    {
        var worldId = Player.Object?.CurrentWorld.RowId ?? 0;
        if (worldId == 0)
        {
            return null;
        }

        var sheet = Svc.Data.GetExcelSheet<World>();
        if (!sheet.TryGetRow(worldId, out var world) || !world.DataCenter.IsValid)
        {
            return null;
        }

        return world.DataCenter.RowId;
    }

    public string? GetInstanceKey()
    {
        if (LastZoneServerId == 0)
        {
            return null;
        }

        var dc = GetDataCenterId();
        if (dc == null)
        {
            return null;
        }

        return $"{dc.Value}.{LastZoneTerritoryId}.{LastZoneServerId}.{LastZoneInstance}";
    }
}

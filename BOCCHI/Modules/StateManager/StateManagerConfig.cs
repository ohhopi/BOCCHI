using Ocelot.Config.Attributes;
using Ocelot.Modules;

namespace BOCCHI.Modules.StateManager;

public class StateManagerConfig : ModuleConfig
{
    [Checkbox]
    [Label("generic.label.show_in_main_window")]
    public bool ShowInMainWindow { get; set; } = true;

    [Checkbox] public bool ShowDebug { get; set; } = false;

    [Checkbox] public bool DebugRestoreLastInstance { get; set; } = false;

    public ushort PersistedInstanceTerritoryId { get; set; }

    public ushort PersistedInstanceServerId { get; set; }

    public ushort PersistedInstanceInstance { get; set; }

    public long PersistedInstanceUpdatedAtUnix { get; set; }
}

using System;
using FFXIVClientStructs.FFXIV.Client.Game;
using Ocelot.Chain;

namespace BOCCHI.ActionHelpers;

public unsafe class Action(ActionType type, uint id)
{
    public ActionType Type
    {
        get => type;
    }

    public uint Id
    {
        get => id;
    }

    public float GetRecastTime()
    {
        var recast = ActionManager.Instance()->GetRecastTime(type, id);
        var elapsed = ActionManager.Instance()->GetRecastTimeElapsed(type, id);

        return recast - elapsed;
    }

    public bool CanCast()
    {
        // GetActionStatus catches shared phantom-job recast groups that GetRecastTime misses for ActionType.GeneralAction.
        return ActionManager.Instance()->GetActionStatus(type, id) == 0;
    }

    public void Cast()
    {
        ActionManager.Instance()->UseAction(type, id);
    }

    public void Cast(uint arg)
    {
        ActionManager.Instance()->UseAction(type, id, arg);
    }

    public Func<Chain> GetCastChain()
    {
        return () => CastOnChain(Chain.Create($"Action({type}, {id})"));
    }

    public Chain CastOnChain(Chain chain)
    {
        return chain
            .Then(_ => CanCast())
            .Then(_ => Cast());
    }
}

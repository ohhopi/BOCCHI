using BOCCHI.ActionHelpers;
using BOCCHI.Data;
using BOCCHI.Modules.Treasure;
using Ocelot.Chain;
using Ocelot.Chain.ChainEx;

namespace BOCCHI.Chains;

public class TreasureSightChain(TreasureModule module) : ChainFactory
{
    private readonly Job StartingJob = Job.Current;

    protected override Chain Create(Chain chain)
    {
        chain.RunIf(() => module.Config.CastTreasureSightUponReturn);

        chain.Then(Job.Freelancer.ChangeToChain);
        // Re-check post-swap (GetActionStatus only sees shared phantom recast reliably on-job); UseAction retries so post-swap transients don't leave WaitToCast hanging.
        chain.ConditionalThen(
            _ => Actions.Freelancer.Treasuresight.CanCast(),
            () => Chain.Create("TreasureSightCast")
                .UseAction(Actions.Freelancer.Treasuresight.Type, Actions.Freelancer.Treasuresight.Id)
                .WaitToCast()
        );
        chain.Then(StartingJob.ChangeToChain);

        return chain;
    }
}

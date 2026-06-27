using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Ocelot.Chain;
using Ocelot.IPC;

namespace BOCCHI.Chains;

public class PathfindingRouteChain(VNavmesh vnav, IReadOnlyList<Vector3> points) : ChainFactory
{
    protected override Chain Create(Chain chain)
    {
        var route = points.Where(point => point != Vector3.Zero).ToList();
        return Chain.Create("PathfindingRoute")
            .ConditionalThen(_ => route.Count > 0, _ => vnav.FollowPath(route, false));
    }
}

namespace DiscGalaxy.Core;

/// <summary>
/// The targets' thrown branches for one step (decision 0058): each flies on (<see cref="HostileBranch.Flown"/>) and hits
/// the player's ship as it comes to its hull, or to the ring of its raised shield (<see cref="ShipReach"/>), at most once
/// on its way out and once on its way back. The raised shield takes the hit as it takes a round, and the branch flies
/// on. While Reflect runs the ship takes nothing, and a branch on its way out is sent home from the ring. A branch whose
/// thrower is broken is gone. It passes over the targets, and sweeps light loose debris aside (<see cref="LooseDebris.Swept"/>).
/// </summary>
public static class HostileBranchFlight
{
    /// <param name="ship">The ship at the end of the step.</param>
    /// <param name="targets">The fight's targets as they are now, for where a branch flies back to.</param>
    public static HostileBranchesResolved Step(Ship ship, IReadOnlyList<HostileBranch> branches, IReadOnlyList<ITarget> targets, ShipParameters parameters, ArenaLayout arena, double deltaSeconds)
    {
        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var reflecting = ship.Signature.Reflecting(parameters.Signature) is not null;
        var flying = new List<HostileBranch>();
        var shipHits = new List<ShipHit>();
        var bounces = new List<ShotHit>();
        var reflections = new List<RoundReflected>();
        var sweeps = new List<BranchSweep>();
        foreach (var thrown in branches)
        {
            if (HostileFire.ShooterOf(thrown.Shooter, targets) is not { IsBroken: false } thrower)
            {
                continue;
            }

            var move = thrown.Flown(thrower.Shape, arena, deltaSeconds);
            if (move.IsBack)
            {
                continue;
            }

            if (move.Bounce is { } bounce)
            {
                bounces.Add(bounce);
            }

            var branch = move.Branch;
            sweeps.Add(new BranchSweep(branch.Shape, (branch.Position - thrown.Position) * (1 / deltaSeconds)));
            // A step moves it by far less than its width, so where it ends the step is enough to tell.
            var point = ShipReach.Blast(struck, new Blast(branch.Position, branch.Thrower.Radius), hull, parameters.Shield, reflecting);
            var hits = point is not null && !branch.Struck && !branch.Touching;
            flying.Add(After(branch, touching: point is not null, hits, reflecting));
            if (!hits)
            {
                continue;
            }

            if (reflecting)
            {
                reflections.Add(new RoundReflected(point!.Value, branch.Shooter, branch.Thrower.Damage));
                continue;
            }

            var hit = struck.Struck(branch.Thrower.Damage, point!.Value, parameters.Shield, branch.Attacker);
            struck = hit.Ship;
            shipHits.Add(hit.Hit);
        }

        return new HostileBranchesResolved(struck, flying, shipHits, bounces, reflections, sweeps);
    }

    /// <summary>True while the target's branch is out.</summary>
    /// <param name="thrower">The target's index in <see cref="Fight.Targets"/>.</param>
    public static bool IsOut(IReadOnlyList<HostileBranch> branches, int thrower)
    {
        return branches.Any(branch => branch.Shooter == thrower);
    }

    /// <summary>The branch after it met the ship or missed it.</summary>
    private static HostileBranch After(HostileBranch branch, bool touching, bool hits, bool reflecting)
    {
        var noted = branch with { Touching = touching, Struck = branch.Struck || hits };
        return hits && reflecting && branch.Leg != BranchLeg.Back ? noted.TurnedBack() : noted;
    }
}

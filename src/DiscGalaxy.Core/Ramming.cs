namespace DiscGalaxy.Core;

/// <summary>
/// The ram of a ship whose Ram runs (decision 0034): each target the hull touches (<see cref="ITarget.Contact"/>)
/// with its center within the ram's angle of the direction of flight (<see cref="RamParameters.Hits"/>) takes the ram's damage, and
/// the ram stops. A shield that covers the target's hull point nearest the ship's center takes the ram as it takes a
/// blast (<see cref="ITarget.Guards"/>): no damage, and the ram stops all the same. The ship takes nothing from the ram;
/// the bump that follows (<see cref="TargetCollisions"/>) pushes them apart as usual. Runs before the bump, which
/// would part them, and broken targets are gone.
/// </summary>
public static class Ramming
{
    public static RamResolved Resolve(Ship ship, ShipParameters parameters, IReadOnlyList<ITarget> targets)
    {
        if (ship.Signature.Ramming(parameters.Signature) is not { } ram)
        {
            return new RamResolved(ship, targets, []);
        }

        var after = targets.ToArray();
        var hits = new List<BodyHit>();
        var hull = parameters.HullShape;
        for (var index = 0; index < after.Length; index++)
        {
            var target = after[index];
            if (target.IsBroken || !ram.Hits(ship.Motion, target.Position) || target.Contact(ship.Motion, hull) is null)
            {
                continue;
            }

            var shielded = target.Guards(ship.Motion.Position);
            after[index] = shielded ? target : target.Damaged(ram.Damage);
            var position = target.NearestPoint(ship.Motion.Position);
            hits.Add(new BodyHit(position, index, shielded, after[index].IsBroken, ram.Damage));
        }

        if (hits.Count == 0)
        {
            return new RamResolved(ship, targets, []);
        }

        var stopped = ship with { Signature = ship.Signature.Stopped(parameters.Signature) };
        return new RamResolved(stopped, after, hits);
    }
}

namespace DiscGalaxy.Core;

/// <summary>
/// Moves the hostile mortars' shells for one step (decision 0046): each bursts on its marked spot when its flight is
/// over, whatever lies between, and takes its damage from the player's ship when the ship's hull, or the ring of its
/// raised shield, reaches into the blast. The raised shield takes the hit as it takes a round (<see cref="Ship.Struck"/>);
/// Reflect does nothing to it, since no round meets the ring. A burst hurts only the player's ship, not the targets.
/// </summary>
public static class MortarFire
{
    /// <param name="ship">The ship at the end of the step.</param>
    public static MortarFireResolved Step(Ship ship, IReadOnlyList<MortarShell> shells, ShipParameters parameters, double deltaSeconds)
    {
        var struck = ship;
        var hull = parameters.HullShape.Placed(ship.Motion.Position, ship.Motion.Heading);
        var flying = new List<MortarShell>();
        var hits = new List<ShipHit>();
        var blasts = new List<Blast>();
        foreach (var lobbed in shells)
        {
            var shell = lobbed with { Age = lobbed.Age + deltaSeconds };
            if (shell.Age < shell.Weapon.FlightSeconds)
            {
                flying.Add(shell);
                continue;
            }

            blasts.Add(new Blast(shell.Spot, shell.Weapon.BlastRadius));
            if (Reached(struck, shell, hull, parameters.Shield) is { } point)
            {
                var hit = struck.Struck(shell.Weapon.Damage, point, parameters.Shield, shell.Source);
                struck = hit.Ship;
                hits.Add(hit.Hit);
            }
        }

        return new MortarFireResolved(struck, flying, hits, blasts);
    }

    /// <summary>
    /// Where the burst reaches the ship: on its raised shield's ring, or at the hull point nearest the burst; null when
    /// the ship is out of reach or destroyed.
    /// </summary>
    /// <param name="hull">The hull outline where the ship is now.</param>
    private static Vec2? Reached(Ship ship, MortarShell shell, Polygon hull, ShieldParameters shield)
    {
        if (ship.IsDestroyed)
        {
            return null;
        }

        var center = ship.Motion.Position;
        if (ship.Shield.On)
        {
            var isInReach = (shell.Spot - center).Length <= shield.Radius + shell.Weapon.BlastRadius;
            return isInReach ? shield.RingPoint(center, shell.Spot) : null;
        }

        var nearest = hull.Contains(shell.Spot) ? shell.Spot : hull.NearestPoint(shell.Spot);
        return (nearest - shell.Spot).Length <= shell.Weapon.BlastRadius ? nearest : null;
    }
}

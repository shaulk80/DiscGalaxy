namespace DiscGalaxy.Core;

/// <summary>
/// Moves the hostile mortars' shells for one step (decision 0046): each bursts on its marked spot when its flight is
/// over, whatever lies between, and takes its damage from the player's ship when the ship's hull, or the ring of its
/// raised shield, reaches into the blast (<see cref="ShipReach"/>). The raised shield takes the hit as it takes a round (<see cref="Ship.Struck"/>);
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

            var blast = new Blast(shell.Spot, shell.Weapon.BlastRadius);
            blasts.Add(blast);
            if (ShipReach.Blast(struck, blast, hull, parameters.Shield) is { } point)
            {
                var hit = struck.Struck(shell.Weapon.Damage, point, parameters.Shield, shell.Source);
                struck = hit.Ship;
                hits.Add(hit.Hit);
            }
        }

        return new MortarFireResolved(struck, flying, hits, blasts);
    }
}

namespace DiscGalaxy.Core;

/// <summary>
/// The targets' strikes of one step (<see cref="ITarget.Strike"/>, a raider's discharge at point-blank range) hit
/// the player's ship as a hostile round does (<see cref="Ship.Struck"/>): a raised shield takes what the bar can pay,
/// the rest comes off the hull. A shielded hit shows on the shield's ring, toward the striker.
/// </summary>
public static class Striking
{
    /// <param name="hull">The ship's hull outline in ship coordinates (<see cref="ShipParameters.HullShape"/>).</param>
    /// <param name="targets">The targets after the bumps.</param>
    /// <param name="seconds">Time since the fight started, after this step.</param>
    public static StrikesResolved Resolve(Ship ship, Polygon hull, IReadOnlyList<ITarget> targets, ShieldParameters shield, ArenaLayout arena, double seconds)
    {
        var struck = ship;
        var after = targets.ToArray();
        var hits = new List<ShipHit>();
        var strikers = new List<int>();
        for (var index = 0; index < after.Length; index++)
        {
            var strike = after[index].Strike(new Surroundings(struck.Motion, targets, index, arena, seconds), hull);
            after[index] = strike.Target;
            if (strike.Hit is not { } hit)
            {
                continue;
            }

            var result = struck.Struck(hit.Damage, HitPoint(struck, hit, shield), shield, strike.Target.Source(ShipAttack.Strike));
            struck = result.Ship;
            hits.Add(result.Hit);
            strikers.Add(index);
        }

        return new StrikesResolved(struck, after, hits, strikers);
    }

    private static Vec2 HitPoint(Ship ship, StrikeHit strike, ShieldParameters shield)
    {
        var center = ship.Motion.Position;
        var toward = strike.Source - center;
        if (!ship.Shield.On || toward.Length == 0)
        {
            return strike.Position;
        }

        return center + (toward * (shield.Radius / toward.Length));
    }
}

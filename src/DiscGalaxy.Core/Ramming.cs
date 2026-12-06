namespace DiscGalaxy.Core;

/// <summary>
/// The rams of one step strike the player's ship as a hostile round does (<see cref="Ship.Struck"/>): a raised shield
/// takes what the bar can pay, the rest comes off the hull. A shielded hit shows on the shield's ring, toward the ram.
/// </summary>
public static class Ramming
{
    public static RamsResolved Strike(Ship ship, IReadOnlyList<RamHit> rams, ShieldParameters shield)
    {
        var struck = ship;
        var hits = new List<ShipHit>();
        foreach (var ram in rams)
        {
            var hit = struck.Struck(ram.Damage, HitPoint(struck, ram, shield), shield);
            struck = hit.Ship;
            hits.Add(hit.Hit);
        }

        return new RamsResolved(struck, hits);
    }

    private static Vec2 HitPoint(Ship ship, RamHit ram, ShieldParameters shield)
    {
        var center = ship.Motion.Position;
        var toward = ram.Position - center;
        if (!ship.Shield.On || toward.Length == 0)
        {
            return ram.Position;
        }

        return center + (toward * (shield.Radius / toward.Length));
    }
}

namespace DiscGalaxy.Core;

/// <summary>
/// A swarm: the unbroken enemies of one kind in a fight (decision 0012). It has no object of its own; its members read
/// the same targets (<see cref="Surroundings"/>), so they come to the same answers in the same step.
/// </summary>
public static class Swarm
{
    /// <summary>The enemy's swarm, itself among it, as it was at the start of the step.</summary>
    public static IEnumerable<Enemy> Members(Enemy enemy, Surroundings around)
    {
        return around.Targets.OfType<Enemy>().Where(mate => IsMate(enemy, mate));
    }

    /// <summary>
    /// The enemy's own side of the ship, radians: the swarm's members are ranked by their angle around the ship, seen
    /// from behind it (ties by their order in the fight), and the bearings are spread evenly around the ship, the
    /// middle rank straight behind it, so the members' paths do not cross. An enemy alone gets straight behind.
    /// </summary>
    public static double Bearing(Enemy enemy, Surroundings around)
    {
        var ship = around.Ship.Position;
        var behind = around.Ship.Heading + Math.PI;
        var own = AngleFromBehind(enemy.Position - ship, behind);
        var count = 0;
        var rank = 0;
        for (var index = 0; index < around.Targets.Count; index++)
        {
            if (around.Targets[index] is not Enemy mate || !IsMate(enemy, mate))
            {
                continue;
            }

            count++;
            var angle = AngleFromBehind(mate.Position - ship, behind);
            if (angle < own || (angle == own && index < around.Self))
            {
                rank++;
            }
        }

        return behind + ((rank - ((count - 1) / 2.0)) * Math.Tau / Math.Max(count, 1));
    }

    /// <summary>True when the other is an unbroken enemy of the enemy's kind, itself included.</summary>
    public static bool IsMate(Enemy enemy, Enemy other)
    {
        return !other.IsBroken && other.Kind.Id == enemy.Kind.Id;
    }

    private static double AngleFromBehind(Vec2 offset, double behind)
    {
        return Math.IEEERemainder(offset.Angle - behind, Math.Tau);
    }
}

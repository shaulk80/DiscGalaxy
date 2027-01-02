namespace DiscGalaxy.Core;

/// <summary>
/// Which of the ship's mines an enemy steers around (decision 0078): the armed ones, for a kind that avoids mines
/// (<see cref="EnemyKind.AvoidsMines"/>). One that is not armed yet is never noticed, and neither is any on the way of an
/// attack (<see cref="EnemyPilot.AttackObstacles"/>).
/// </summary>
public static class MineWatch
{
    /// <summary>The room round each armed mine in which the enemy's center might set it off, whichever way the enemy lies; none for a kind that does not avoid mines.</summary>
    public static IEnumerable<Circle> Rooms(Enemy enemy, Surroundings around)
    {
        if (!enemy.Kind.AvoidsMines)
        {
            return [];
        }

        var reach = enemy.Kind.HullShape.Reach;
        return around.Mines.Where(mine => mine.IsArmed).Select(mine => new Circle(mine.Position, mine.Weapon.TriggerRadius + reach));
    }
}

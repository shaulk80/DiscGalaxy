namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy round the player's ship at a distance, shared by the parts that circle (<see cref="SkirmishPart"/>,
/// <see cref="LayPart"/>; <see cref="ThrowPilot"/> uses its <see cref="Goal"/>): at full thrust to a point at the
/// distance from the ship and some way farther round it than the enemy is now, on the way it already flies. So it
/// circles a ship that stays and draws away from one that comes near.
/// </summary>
internal static class Circling
{
    /// <param name="distance">Pixels from the ship it circles at.</param>
    /// <param name="lead">Radians round the ship that the point it flies to lies ahead of it.</param>
    /// <param name="clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
    /// <param name="spacing">Pixels to another of its kind below which it flies aside; 0 for none.</param>
    public static ShipInput Steer(Enemy enemy, double distance, double lead, double clearance, double spacing, Surroundings around, double deltaSeconds)
    {
        var goal = Goal(enemy, distance, lead, clearance, around);
        return PassPilot.FlyTo(enemy, goal, EnemyPilot.ShipAndObstacles(enemy, around), clearance, spacing, around, deltaSeconds);
    }

    /// <summary>The point it flies to: at the distance from the ship, the lead farther round it on the way it already flies.</summary>
    public static Vec2 Goal(Enemy enemy, double distance, double lead, double clearance, Surroundings around)
    {
        var fromShip = enemy.Position - around.Ship.Position;
        var way = fromShip.Cross(enemy.Velocity) < 0 ? -1 : 1;
        var bearing = fromShip.Angle + (way * lead);
        return EnemyPilot.Clear(enemy, clearance, around.Ship.Position + (Vec2.FromAngle(bearing) * distance), around);
    }

    /// <summary>The range check of a part's lead: half a turn and more would send the enemy across the ship to the other side.</summary>
    /// <param name="name">How error messages name the value, such as "phases[0].skirmish.lead".</param>
    public static string? LeadError(string name, double lead)
    {
        if (double.IsFinite(lead) && lead > 0 && lead < Math.PI)
        {
            return null;
        }

        return $"'{name}' must be a number above 0 and below pi.";
    }
}

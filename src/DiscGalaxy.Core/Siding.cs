namespace DiscGalaxy.Core;

/// <summary>
/// Flies one of a pair on its side of the ship, opposite its partner, shared by the parts flown in pairs
/// (<see cref="SidesPart"/>, <see cref="CrossbeamPart"/>). The line between the two, as they are now, moved onto the ship gives
/// each its place, so they part to the two sides they are nearest to and never cross. The line may turn round the ship.
/// Near the wall, where a place would lie outside, it turns along the wall instead.
/// </summary>
internal static class Siding
{
    /// <param name="partner">The partner's index in <see cref="Surroundings.Targets"/>.</param>
    /// <param name="distance">Pixels from the ship to its place.</param>
    /// <param name="follow">The share of the ship's velocity it matches: 1 keeps pace with it, less falls behind a ship that flies on.</param>
    /// <param name="sweep">Radians a second the pair turns round the ship, the way it already turns.</param>
    /// <param name="clearance">Pixels it keeps from asteroids, the wall and the ship.</param>
    public static ShipInput Steer(Enemy enemy, int partner, double distance, double follow, double sweep, double clearance, Surroundings around, double deltaSeconds)
    {
        var mate = around.Targets[partner];
        var lead = sweep / PassPilot.CatchUpPerSecond;
        var place = Place(enemy, Axis(enemy, mate, lead, around), distance, clearance, around);
        var wanted = (around.Ship.Velocity * follow) + ((place - enemy.Position) * PassPilot.CatchUpPerSecond);
        return PassPilot.FlyAt(enemy, wanted, clearance, around, deltaSeconds);
    }

    /// <summary>
    /// True when the ship lies between the two: the line between them passes it within the tolerance, and each is that
    /// near to its distance. Reads both from the list of targets, so both partners see the same.
    /// </summary>
    public static bool InPlace(int partner, double distance, double tolerance, Surroundings around)
    {
        var ship = around.Ship.Position;
        var first = around.Targets[Math.Min(around.Self, partner)].Position;
        var second = around.Targets[Math.Max(around.Self, partner)].Position;
        var isNearLine = (new Segment(first, second).NearestPoint(ship) - ship).Length <= tolerance;
        Vec2[] places = [first, second];
        return isNearLine && places.All(place => Math.Abs((place - ship).Length - distance) <= tolerance);
    }

    /// <summary>Unit vector from the ship to the enemy's side: from its partner to it, turned on by the lead.</summary>
    private static Vec2 Axis(Enemy enemy, ITarget mate, double lead, Surroundings around)
    {
        var apart = enemy.Position - mate.Position;
        if (apart.Length == 0)
        {
            // On one spot they have no line; the order in the fight gives each its side.
            return Vec2.FromAngle(around.Self < enemy.Phase.Partner ? 0 : Math.PI);
        }

        var way = apart.Cross(enemy.Velocity - mate.Velocity) < 0 ? -1 : 1;
        return Vec2.FromAngle(apart.Angle + (way * lead));
    }

    private static Vec2 Place(Enemy enemy, Vec2 axis, double distance, double clearance, Surroundings around)
    {
        var ship = around.Ship.Position;
        var limit = around.Arena.Radius - clearance - enemy.Kind.HullShape.Reach;
        Vec2[] places = [ship + (axis * distance), ship - (axis * distance)];
        var side = places.All(place => place.Length <= limit) ? axis : AlongWall(ship, axis);
        return EnemyPilot.Clear(enemy, clearance, ship + (side * distance), around);
    }

    /// <summary>The unit vector along the wall nearest to the axis, at the ship's bearing from the arena's center.</summary>
    private static Vec2 AlongWall(Vec2 ship, Vec2 axis)
    {
        if (ship.Length == 0)
        {
            return axis;
        }

        var along = new Vec2(-ship.Y, ship.X) * (1 / ship.Length);
        return along.Dot(axis) >= 0 ? along : along * -1;
    }
}

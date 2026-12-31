namespace DiscGalaxy.Core;

/// <summary>
/// Pushes that bend an enemy's way to its goal (<see cref="EnemyPilot"/>): around an obstacle on the straight way
/// (<see cref="Avoid"/>), and sideways off swarm mates too near (<see cref="Aside"/>). Each is added to the unit
/// direction toward the goal, so a push of 1 turns the way by 45 degrees. A planet is too large for a push:
/// the way leads round it (<see cref="Round"/>).
/// </summary>
public static class Steering
{
    /// <summary>The push off an obstacle straight ahead and near; it fades with the obstacle's distance.</summary>
    private const double AvoidWeight = 2;

    /// <summary>The sideways push off a mate at the same spot; it fades to nothing at the spacing.</summary>
    private const double AsideWeight = 1.5;

    /// <summary>A mate within this share of its distance from the line of the way counts as straight ahead or behind.</summary>
    private const double SideTolerance = 0.05;

    /// <summary>Pixels a way round a planet stays outside the room it keeps, so <see cref="Avoid"/> does not push it as well.</summary>
    private const double RoundMargin = 10;

    /// <summary>Radians a way round a planet turns outward from one that is nearer to it than that.</summary>
    private const double OutwardTilt = 0.1;

    /// <summary>How far a way that would lead down to a planet that is too near leads up instead, for a unit direction.</summary>
    private const double LeastClimb = 0.2;

    /// <summary>With the goal this near to straight behind the planet's middle, as a share of the way there, the way already flown decides the side.</summary>
    private const double StraightBehind = 0.1;

    /// <summary>
    /// A push to the side for the nearest obstacle that the straight way, <paramref name="reach"/> pixels along
    /// <paramref name="direction"/>, passes closer than its radius plus <paramref name="clearance"/>; zero when the
    /// way is free. The push points away from the obstacle's center and is strongest when the obstacle is near.
    /// Obstacles behind are left alone, except one already nearer than its radius plus the clearance, which pushes
    /// straight away from its center as well, harder the deeper the enemy is in.
    /// </summary>
    /// <param name="direction">Unit vector of the straight way.</param>
    /// <param name="obstacles">Circles that already include the enemy's own size.</param>
    public static Vec2 Avoid(Vec2 position, Vec2 direction, double reach, IEnumerable<Circle> obstacles, double clearance)
    {
        var ahead = Vec2.Zero;
        var outward = Vec2.Zero;
        var nearest = double.PositiveInfinity;
        foreach (var obstacle in obstacles)
        {
            var offset = obstacle.Center - position;
            var room = obstacle.Radius + clearance;
            var distance = offset.Length;
            if (distance > 0 && distance < room)
            {
                outward += offset * (-AvoidWeight * (1 - (distance / room)) / distance);
            }

            var along = offset.Dot(direction);
            var across = offset - (direction * along);
            var gap = across.Length;
            if (along <= 0 || along > reach + room || gap >= room || along >= nearest)
            {
                continue;
            }

            nearest = along;
            var side = gap > 0 ? across * (-1 / gap) : direction.Rotated(Math.PI / 2);
            ahead = side * (AvoidWeight * (1 - (along / (reach + room))));
        }

        return ahead + outward;
    }

    /// <summary>
    /// A way that leads down to a planet, though the position is already nearer to it than it should be, with a slight climb
    /// in place of the descent, or on an attack no steeper than the aim: a push off something else must not press an enemy onto the
    /// surface. Any other way stays as it is.
    /// </summary>
    /// <param name="aim">Unit vector toward the point an attack aims at, before the pushes; null for a way that is no attack.</param>
    /// <param name="center">The planet's middle.</param>
    /// <param name="room">Pixels to keep between the position and the planet's middle.</param>
    public static Vec2 Level(Vec2 position, Vec2 way, Vec2? aim, Vec2 center, double room)
    {
        var offset = position - center;
        var height = offset.Length;
        if (height == 0 || height >= room)
        {
            return way;
        }

        var up = offset * (1 / height);
        var climb = way.Dot(up);
        var least = Math.Min(LeastClimb, aim?.Dot(up) ?? LeastClimb);
        return climb >= least ? way : way + (up * (least - climb));
    }

    /// <summary>
    /// A push across <paramref name="direction"/> away from every other position nearer than
    /// <paramref name="spacing"/>, stronger the nearer it is; zero when none is. Only sideways, so a mate never brakes
    /// the way or pushes it back (decision 0025): one beside slides off to the other side, one straight ahead or behind
    /// splits off, the one ahead to the right of the way and the one behind to the left. A position exactly on this
    /// one gives no push, since it has no side.
    /// </summary>
    /// <param name="direction">Unit vector of the way, or of the nose for one that holds.</param>
    public static Vec2 Aside(Vec2 position, Vec2 direction, IEnumerable<Vec2> others, double spacing)
    {
        var push = Vec2.Zero;
        foreach (var other in others)
        {
            var offset = position - other;
            var distance = offset.Length;
            if (distance > 0 && distance < spacing)
            {
                push += Side(offset, direction) * (AsideWeight * (1 - (distance / spacing)));
            }
        }

        return push;
    }

    /// <summary>
    /// Where to fly for a goal with a planet in between: along the line that just clears it, on the side where the goal is
    /// nearer. A goal in sight is flown at as it is, even one low over the surface.
    /// </summary>
    /// <param name="direction">Unit vector of the straight way to the goal.</param>
    /// <param name="distance">Pixels to the goal.</param>
    /// <param name="room">Pixels to keep between the position and the planet's middle.</param>
    /// <param name="velocity">How it flies now, which decides the side when both are as good.</param>
    /// <returns>A unit vector.</returns>
    public static Vec2 Round(Vec2 position, Vec2 direction, double distance, Circle planet, double room, Vec2 velocity)
    {
        if (new Segment(position, position + (direction * distance)).EntersAt(planet) is null)
        {
            return direction;
        }

        var toCenter = planet.Center - position;
        var height = toCenter.Length;
        var turn = toCenter.Cross(direction);
        var isStraightBehind = Math.Abs(turn) < StraightBehind * height;
        var flown = toCenter.Cross(velocity);
        var side = (isStraightBehind && flown != 0 ? flown : turn) < 0 ? -1 : 1;
        var wide = room + RoundMargin;
        var angle = height > wide ? Math.Asin(wide / height) : (Math.PI / 2) + OutwardTilt;
        return Vec2.FromAngle(toCenter.Angle + (side * angle));
    }

    /// <summary>The unit vector across the direction on the offset's side; for an offset along it, right when ahead, left when behind.</summary>
    private static Vec2 Side(Vec2 offset, Vec2 direction)
    {
        var along = offset.Dot(direction);
        var across = offset - (direction * along);
        var length = across.Length;
        if (length > SideTolerance * offset.Length)
        {
            return across * (1 / length);
        }

        return direction.Rotated(along >= 0 ? Math.PI / 2 : -Math.PI / 2);
    }
}

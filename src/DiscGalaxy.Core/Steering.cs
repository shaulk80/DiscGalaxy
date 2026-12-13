namespace DiscGalaxy.Core;

/// <summary>
/// Pushes that bend an enemy's way to its goal (<see cref="EnemyPilot"/>): around an obstacle on the straight way
/// (<see cref="Avoid"/>), and sideways off swarm mates too near (<see cref="Aside"/>). Each is added to the unit
/// direction toward the goal, so a push of 1 turns the way by 45 degrees.
/// </summary>
public static class Steering
{
    /// <summary>The push off an obstacle straight ahead and near; it fades with the obstacle's distance.</summary>
    private const double AvoidWeight = 2;

    /// <summary>The sideways push off a mate at the same spot; it fades to nothing at the spacing.</summary>
    private const double AsideWeight = 1.5;

    /// <summary>A mate within this share of its distance from the line of the way counts as straight ahead or behind.</summary>
    private const double SideTolerance = 0.05;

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

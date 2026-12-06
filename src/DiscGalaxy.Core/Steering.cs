namespace DiscGalaxy.Core;

/// <summary>
/// Pushes that bend an enemy's way to its goal (<see cref="EnemyPilot"/>): around an obstacle on the straight way
/// (<see cref="Avoid"/>), and away from other enemies too near (<see cref="Apart"/>). Each is added to the unit
/// direction toward the goal, so a push of 1 turns the way by 45 degrees.
/// </summary>
public static class Steering
{
    /// <summary>The push off an obstacle straight ahead and near; it fades with the obstacle's distance.</summary>
    private const double AvoidWeight = 2;

    /// <summary>The push off another enemy at the same spot; it fades to nothing at the spacing.</summary>
    private const double ApartWeight = 1.5;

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
    /// A push away from every other position nearer than <paramref name="spacing"/>, stronger the nearer it is; zero
    /// when none is. A position exactly on this one gives no push, since it has no side.
    /// </summary>
    public static Vec2 Apart(Vec2 position, IEnumerable<Vec2> others, double spacing)
    {
        var push = Vec2.Zero;
        foreach (var other in others)
        {
            var offset = position - other;
            var distance = offset.Length;
            if (distance > 0 && distance < spacing)
            {
                push += offset * (ApartWeight * (1 - (distance / spacing)) / distance);
            }
        }

        return push;
    }
}

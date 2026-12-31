namespace DiscGalaxy.Core;

/// <summary>
/// Keeps an enemy from flying itself into the planet (decision 0071), whatever its behavior wants: on a course that would hurt
/// it, it brakes just in time to come down softly. The pilots fly round the planet (<see cref="Steering.Round"/>), but this is what
/// saves an enemy that the pull has bent off its way, or that attacks a ship which lies low over the surface. The
/// brake is all it has: pushed hard from near, it crashes.
/// </summary>
internal static class PlanetGuard
{
    /// <summary>It comes down at this share of the speed that starts to hurt.</summary>
    private const double SafeShare = 0.7;

    /// <summary>Pixels above the surface at which it wants to be that slow, since the pull bends its course down on the way.</summary>
    private const double Margin = 25;

    /// <summary>The input, with the brake in place of the engines when the enemy is about to crash; its turn stays, so an aim is not spoiled.</summary>
    /// <param name="motion">The enemy's motion at the start of the step, after any kick.</param>
    public static ShipInput Guarded(ShipState motion, ShipInput input, EnemyKind kind, ArenaLayout arena)
    {
        return IsCrashing(motion, kind, arena) ? input with { Thrust = 0, Strafe = 0, Brake = 1 } : input;
    }

    /// <summary>True when the enemy, flying straight on, would hit the planet hard and has only just the room to brake for it.</summary>
    public static bool IsCrashing(ShipState motion, EnemyKind kind, ArenaLayout arena)
    {
        var speed = motion.Velocity.Length;
        if (arena.Planet is not { } planet || speed <= planet.Impact.FreeSpeed * SafeShare)
        {
            return false;
        }

        var direction = motion.Velocity * (1 / speed);
        var toCenter = planet.Shape.Center - motion.Position;
        var along = toCenter.Dot(direction);
        var room = planet.Radius + kind.HullShape.Reach + Margin;
        var across = toCenter.Cross(direction);
        if (along <= 0 || Math.Abs(across) >= room)
        {
            return false;
        }

        // The course meets the surface at this slope: 1 for straight down, 0 for grazing it.
        var slope = Math.Sqrt(1 - (across * across / (room * room)));
        var safeSpeed = planet.Impact.FreeSpeed * SafeShare / slope;
        var braking = kind.Flight.BrakeDeceleration - (planet.Gravity.Surface * kind.GravityShare);
        var distance = along - (room * slope);
        return speed > safeSpeed && (braking <= 0 || distance <= ((speed * speed) - (safeSpeed * safeSpeed)) / (2 * braking));
    }
}

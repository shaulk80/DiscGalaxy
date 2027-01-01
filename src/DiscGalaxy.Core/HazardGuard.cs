namespace DiscGalaxy.Core;

/// <summary>
/// Keeps an enemy from flying itself into the planet (decision 0071) or into the star's heat (decision 0072), whatever its behavior
/// wants: on a course that would hurt it, it brakes just in time. The pilots fly round both (<see cref="Steering.Round"/>), but this is what
/// saves an enemy that the pull has bent off its way, or that attacks a ship which lies low. The brake is all it has: pushed
/// hard from near, it crashes, or gets into the heat, which it then leaves by the shortest way that the ship leaves free.
/// </summary>
internal static class HazardGuard
{
    /// <summary>Pixels off the edge at which it wants to be that slow, since the pull bends its course down on the way.</summary>
    private const double Margin = 25;

    /// <summary>Pixels off the heat at which an enemy that leaves it has got away.</summary>
    private const double AwayFromHeat = 10;

    /// <summary>Pixels it keeps from the ship on its way out of the heat, and how far ahead it looks for it: a ship above it must not pin it there.</summary>
    private const double ShipClearance = 50;

    private const double ShipReach = 150;

    /// <summary>Pixels a second into the heat above which an enemy there brakes; a slower one, such as after a bump, keeps the speed it has to the side.</summary>
    private const double FastIn = 60;

    /// <summary>
    /// The input, but the way out for an enemy in the heat, and the brake in place of the engines for one that is about to crash; that one's
    /// turn stays, so an aim is not spoiled.
    /// </summary>
    /// <param name="motion">The enemy's motion at the start of the step, after any kick.</param>
    public static ShipInput Guarded(ShipState motion, ShipInput input, EnemyKind kind, Surroundings around, double deltaSeconds)
    {
        if (around.Arena.Hazard is { IsHot: true } star && (motion.Position - star.Zone.Center).Length < star.Zone.Radius + AwayFromHeat)
        {
            return Leaving(motion, star.Zone.Center, kind, around.Ship, deltaSeconds);
        }

        return IsCrashing(motion, kind, around.Arena) ? input with { Thrust = 0, Strafe = 0, Brake = 1 } : input;
    }

    /// <summary>True when the enemy, flying straight on, would hit the planet hard, or get into the heat, and has only just the room to brake for it.</summary>
    public static bool IsCrashing(ShipState motion, EnemyKind kind, ArenaLayout arena)
    {
        var speed = motion.Velocity.Length;
        if (arena.Hazard is not { } hazard || speed <= hazard.SafeSpeed)
        {
            return false;
        }

        var direction = motion.Velocity * (1 / speed);
        var toCenter = hazard.Zone.Center - motion.Position;
        var along = toCenter.Dot(direction);
        // The hull meets a planet's surface; the heat burns by where the ship's middle is.
        var size = hazard.IsHot ? 0 : kind.HullShape.Reach;
        var room = hazard.Zone.Radius + size + Margin;
        var across = toCenter.Cross(direction);
        if (along <= 0 || Math.Abs(across) >= room)
        {
            return false;
        }

        // The course meets the edge at this slope: 1 for straight down, 0 for grazing it.
        var slope = Math.Sqrt(1 - (across * across / (room * room)));
        var safeSpeed = hazard.SafeSpeed / slope;
        var braking = kind.Flight.BrakeDeceleration - (hazard.Gravity.Surface * kind.GravityShare);
        var distance = along - (room * slope);
        return speed > safeSpeed && (braking <= 0 || distance <= ((speed * speed) - (safeSpeed * safeSpeed)) / (2 * braking));
    }

    /// <summary>Away from the middle, past the ship if that is in the way, on every engine it has, its nose turning that way, and on the brake while it still flies in fast.</summary>
    private static ShipInput Leaving(ShipState motion, Vec2 center, EnemyKind kind, ShipState ship, double deltaSeconds)
    {
        var up = ArenaCollisions.AwayFromCenter(motion, center);
        var bent = up + Steering.Avoid(motion.Position, up, ShipReach, [new Circle(ship.Position, kind.HullShape.Reach)], ShipClearance);
        var away = bent.Length > 0 ? bent * (1 / bent.Length) : up;
        var nose = Vec2.FromAngle(motion.Heading);
        var gap = Math.IEEERemainder(away.Angle - motion.Heading, Math.Tau);
        return ShipInput.None with
        {
            Turn = Math.Clamp(gap / (kind.Flight.TurnRate * deltaSeconds), -1, 1),
            Thrust = Math.Max(0, away.Dot(nose)),
            Strafe = away.Dot(nose.Rotated(Math.PI / 2)),
            Brake = motion.Velocity.Dot(up) < -FastIn ? 1 : 0,
        };
    }
}

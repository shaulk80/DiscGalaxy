namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy that holds off at mid-range with its nose on the ship (<see cref="ThrowPart"/>). Far from the ship, or
/// with an asteroid between them, it flies nose first to a point farther round the ship at its distance. Near its distance
/// it turns its nose to the ship and slides round it with its side engines, so it is no still target between its throws.
/// To throw it stops, and before the branch leaves it stops turning too, so the pilot can fly out of the line that warns
/// of it. It has no engine that pushes back, so from a ship that comes too near after a throw it turns away and flies off,
/// its back open; it turns round again in time for its next throw, so staying near it is no answer (owner's hand test).
/// </summary>
public static class ThrowPilot
{
    /// <summary>It turns from flying to sliding this share of its distance before it is there.</summary>
    private const double SlideShare = 1.0 / 3;

    /// <param name="missile">Where the missile is that it guards against (<see cref="ThrowPart.MissileReaction"/>): it flies the same way with its nose, and the branch there, on the missile; null for none.</param>
    internal static ShipInput Steer(Enemy enemy, ThrowPart part, Vec2? missile, Surroundings around, double deltaSeconds)
    {
        if (enemy.Gun.Signaling)
        {
            var nose = Vec2.FromAngle(enemy.Motion.Heading);
            return Slid(enemy, Vec2.Zero, IsSteady(enemy) ? nose : Aim(enemy, around.Ship), deltaSeconds);
        }

        var toShip = around.Ship.Position - enemy.Position;
        var goal = Circling.Goal(enemy, part.Distance, part.Lead, part.Clearance, around);
        var obstacles = EnemyPilot.ShipAndObstacles(enemy, around);
        var flies = Flies(enemy, part, toShip.Length, around);
        if (flies && missile is null)
        {
            return PassPilot.FlyTo(enemy, goal, obstacles, part.Clearance, part.Spacing, around, deltaSeconds);
        }

        var way = EnemyPilot.Way(enemy, goal - enemy.Position, obstacles, part.Clearance, part.Spacing, around);
        var speed = flies ? enemy.Kind.Flight.MaxSpeed : part.SlideSpeed;
        var facing = enemy.Gun.Cooldown > 0 || enemy.Phase.HoldsBack ? toShip : Aim(enemy, around.Ship);
        return Slid(enemy, Vec2.FromAngle(way.Angle) * speed, missile - enemy.Position ?? facing, deltaSeconds);
    }

    /// <summary>True in the last part of the wind-up, when the enemy no longer turns (<see cref="ThrowerParameters.Steady"/>).</summary>
    private static bool IsSteady(Enemy enemy)
    {
        return enemy.Kind.Thrower?.IsSteady(enemy.Gun.WindUp) == true;
    }

    /// <summary>From the enemy's nose to where a branch thrown now would meet the ship; along the nose for a kind without a thrower.</summary>
    internal static Vec2 Aim(Enemy enemy, ShipState ship)
    {
        return enemy.Kind.Thrower is { } thrower
            ? thrower.Target(enemy.NosePoint, ship, enemy.Kind.AimLead) - enemy.Position
            : Vec2.FromAngle(enemy.Motion.Heading);
    }

    /// <summary>
    /// True when an asteroid is in the way of a throw that winds up now, to the ship or to the point it aims at, from where
    /// the enemy will have come to rest by then.
    /// </summary>
    internal static bool IsThrowBlocked(Enemy enemy, Surroundings around)
    {
        var slide = enemy.Velocity * (enemy.Velocity.Length / (2 * enemy.Kind.Flight.StrafeAcceleration));
        var from = enemy.Position + slide;
        return Blocked(enemy, from, around.Ship.Position, around.Arena)
            || Blocked(enemy, from, enemy.Position + Aim(enemy, around.Ship), around.Arena);
    }

    /// <summary>True when a branch the enemy throws from the point at the target would meet an asteroid with its rim before its rim reaches the target.</summary>
    private static bool Blocked(Enemy enemy, Vec2 from, Vec2 target, ArenaLayout arena)
    {
        var way = target - from;
        var distance = way.Length;
        if (enemy.Kind.Thrower is not { } thrower || distance == 0)
        {
            return false;
        }

        var leaves = Math.Min(distance, enemy.Shape.Radius);
        var meets = Math.Max(leaves, distance - thrower.Radius);
        var flight = new Segment(from + (way * (leaves / distance)), from + (way * (meets / distance)));
        return HostileBranch.MeetsAsteroid(flight, thrower.Radius, arena);
    }

    /// <summary>True when it flies nose first: too near between throws, too far to slide there, or without a clear line to the ship.</summary>
    private static bool Flies(Enemy enemy, ThrowPart part, double distance, Surroundings around)
    {
        var stopping = EnemyPilot.StoppingDistance(enemy, RaidPilot.ClosingSpeed(enemy, around.Ship));
        return (distance < part.NearDistance && HasTimeToFlyOff(enemy))
            || distance - stopping > part.Distance * (1 + SlideShare)
            || Blocked(enemy, enemy.Position, around.Ship.Position, around.Arena);
    }

    /// <summary>True while its next throw is farther off than half a turn takes, so it can show its back and still face the ship when it is ready.</summary>
    private static bool HasTimeToFlyOff(Enemy enemy)
    {
        return enemy.Gun.Cooldown > Math.PI / enemy.Kind.Flight.TurnRate;
    }

    /// <summary>
    /// Turns the nose onto the facing, and brings the velocity to the wanted one with the engine, the side engines and
    /// the brake; the brake only takes speed away along the nose, where nothing else can.
    /// </summary>
    private static ShipInput Slid(Enemy enemy, Vec2 wanted, Vec2 facing, double deltaSeconds)
    {
        var flight = enemy.Kind.Flight;
        var nose = Vec2.FromAngle(enemy.Motion.Heading);
        var right = nose.Rotated(Math.PI / 2);
        var missing = wanted - enemy.Velocity;
        var ahead = missing.Dot(nose);
        var brakes = ahead < 0 && enemy.Velocity.Dot(nose) > 0;
        return EnemyPilot.Turned(enemy, facing, deltaSeconds) with
        {
            Thrust = Math.Clamp(ahead / (flight.Acceleration * deltaSeconds), 0, 1),
            Strafe = Math.Clamp(missing.Dot(right) / (flight.StrafeAcceleration * deltaSeconds), -1, 1),
            Brake = brakes ? Math.Clamp(-ahead / (flight.BrakeDeceleration * deltaSeconds), 0, 1) : 0,
        };
    }
}

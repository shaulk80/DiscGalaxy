namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy through the phases of an attack pass (<see cref="RunInPart"/>, <see cref="BreakAwayPart"/>,
/// <see cref="RegroupPart"/>, <see cref="FlankPart"/>): on its way to a goal (<see cref="FlyTo"/>), or to a point where
/// it waits for its swarm (<see cref="GatherAt"/>). The way-finding and the turn are shared with the other pilots
/// (<see cref="EnemyPilot"/>).
/// </summary>
public static class PassPilot
{
    /// <summary>How quickly an enemy closes the gap to a place it keeps beside something: the share of the gap flown in a second.</summary>
    internal const double CatchUpPerSecond = 2;

    /// <summary>At the gathering point it stops within this share of the arrive radius.</summary>
    private const double HoldShare = 0.5;

    /// <summary>A scattering enemy looks this many pixels ahead for obstacles, at most.</summary>
    private const double ScatterReach = 300;

    /// <summary>
    /// Turns the nose onto the way to the goal, bent around the obstacles and sideways off its swarm mates
    /// (<see cref="EnemyPilot.Way"/>); the engine thrusts while that way is ahead and brakes while it turns around, so
    /// the turn stays tight.
    /// </summary>
    /// <param name="obstacles">Circles that already include the enemy's own size.</param>
    internal static ShipInput FlyTo(Enemy enemy, Vec2 goal, IEnumerable<Circle> obstacles, double clearance, double spacing, Surroundings around, double deltaSeconds)
    {
        var way = EnemyPilot.Way(enemy, goal - enemy.Position, obstacles, clearance, spacing, around);
        var flies = Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone;
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>
    /// Flies at the wanted velocity: the nose turns onto it, bent around the asteroids and the ship, and the engine thrusts
    /// or brakes to its speed. For an enemy that keeps a place beside something that moves; add the gap to the place times
    /// <see cref="CatchUpPerSecond"/> to what it keeps pace with.
    /// </summary>
    internal static ShipInput FlyAt(Enemy enemy, Vec2 wanted, double clearance, Surroundings around, double deltaSeconds)
    {
        var way = EnemyPilot.Way(enemy, wanted, ShipAndAsteroids(enemy, around), clearance, 0, around);
        var faces = Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone;
        var flies = faces && enemy.Velocity.Dot(way * (1 / way.Length)) < wanted.Length;
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>
    /// Flies to the point around the ship and the asteroids, and brakes once it could not stop short of it any more;
    /// there it stops thrusting, brakes while it still closes in, points its nose where the ship's points and strafes
    /// off mates nearer than the spacing.
    /// </summary>
    internal static ShipInput GatherAt(Enemy enemy, Vec2 point, double arriveRadius, double clearance, double spacing, Surroundings around, double deltaSeconds)
    {
        var toPoint = point - enemy.Position;
        var distance = toPoint.Length;
        var holdRadius = arriveRadius * HoldShare;
        var closingSpeed = distance > 0 ? (enemy.Velocity - around.Ship.Velocity).Dot(toPoint) / distance : 0;
        if (distance <= holdRadius)
        {
            return EnemyPilot.Turned(enemy, Vec2.FromAngle(around.Ship.Heading), deltaSeconds) with
            {
                Brake = closingSpeed > 0 ? 1 : 0,
                Strafe = EnemyPilot.SideStep(enemy, spacing, around),
            };
        }

        var flown = FlyTo(enemy, point, ShipAndAsteroids(enemy, around), clearance, spacing, around, deltaSeconds);
        var arriving = EnemyPilot.StoppingDistance(enemy, closingSpeed) >= distance - holdRadius;
        return arriving ? flown with { Thrust = 0, Brake = 1 } : flown;
    }

    /// <summary>
    /// The direction, radians, a scattering enemy dashes in (<see cref="ScatterParameters"/>): straight away from the mate
    /// the missile is locked on, where it will burst, bent around obstacles. The locked one itself, and one on the same
    /// spot, leaves across the missile's flight, to the side with fewer mates near it (<see cref="AcrossFlight"/>).
    /// </summary>
    /// <param name="missile">A missile locked on one of the enemy's swarm.</param>
    internal static double ScatterBearing(Enemy enemy, Missile missile, double clearance, Surroundings around)
    {
        var fromBurst = missile.Target is { } target ? enemy.Position - around.Targets[target].Position : Vec2.Zero;
        var away = fromBurst.Length > 0 ? fromBurst : AcrossFlight(enemy, missile, around);
        var toGoal = away * (ScatterReach / away.Length);
        return EnemyPilot.Way(enemy, toGoal, ShipAndAsteroids(enemy, around), clearance, 0, around).Angle;
    }

    /// <summary>Full engines in the direction of the dash, its nose still; the strafe keeps its side grip from taking the dash away.</summary>
    internal static ShipInput ScatterOn(Enemy enemy, double bearing)
    {
        var direction = Vec2.FromAngle(bearing);
        var nose = Vec2.FromAngle(enemy.Motion.Heading);
        return ShipInput.None with
        {
            Thrust = Math.Max(0, direction.Dot(nose)),
            Strafe = direction.Dot(nose.Rotated(Math.PI / 2)),
        };
    }

    /// <summary>Across the missile's flight, away from the middle of its mates; with none to a side, the side it already moves to.</summary>
    private static Vec2 AcrossFlight(Enemy enemy, Missile missile, Surroundings around)
    {
        var across = Vec2.FromAngle(missile.Heading + (Math.PI / 2));
        var crowded = EnemyPilot.Mates(enemy, around).Sum(mate => (mate - enemy.Position).Dot(across));
        var side = crowded != 0 ? -crowded : enemy.Velocity.Dot(across);
        return side >= 0 ? across : across * -1;
    }

    /// <summary>What an enemy that does not attack steers around: the asteroids and the player's ship, each grown by the enemy's size.</summary>
    internal static IEnumerable<Circle> ShipAndAsteroids(Enemy enemy, Surroundings around)
    {
        return EnemyPilot.Obstacles(enemy, around).Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
    }
}

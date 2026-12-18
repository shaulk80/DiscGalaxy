namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy through the phases of an attack pass (<see cref="RunInPart"/>, <see cref="BreakAwayPart"/>,
/// <see cref="RegroupPart"/>, <see cref="FlankPart"/>): on its way to a goal (<see cref="FlyTo"/>), or to a point where
/// it waits for its swarm (<see cref="GatherAt"/>). The way-finding and the turn are shared with the other pilots
/// (<see cref="EnemyPilot"/>).
/// </summary>
public static class PassPilot
{
    /// <summary>At the gathering point it stops within this share of the arrive radius.</summary>
    private const double HoldShare = 0.5;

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
                Strafe = SideStep(enemy, spacing, around),
            };
        }

        var flown = FlyTo(enemy, point, ShipAndAsteroids(enemy, around), clearance, spacing, around, deltaSeconds);
        var arriving = EnemyPilot.StoppingDistance(enemy, closingSpeed) >= distance - holdRadius;
        return arriving ? flown with { Thrust = 0, Brake = 1 } : flown;
    }

    /// <summary>What an enemy that does not attack steers around: the asteroids and the player's ship, each grown by the enemy's size.</summary>
    internal static IEnumerable<Circle> ShipAndAsteroids(Enemy enemy, Surroundings around)
    {
        return EnemyPilot.Obstacles(enemy, around).Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
    }

    /// <summary>
    /// Strafe input, -1 (left) to 1 (right), that slides a holding enemy sideways off its mates nearer than the
    /// spacing (<see cref="Steering.Aside"/>, across the nose), so a gathered swarm does not stack into one sprite.
    /// </summary>
    private static double SideStep(Enemy enemy, double spacing, Surroundings around)
    {
        var nose = Vec2.FromAngle(enemy.Motion.Heading);
        var aside = Steering.Aside(enemy.Position, nose, EnemyPilot.Mates(enemy, around), spacing);
        return Math.Clamp(aside.Dot(nose.Rotated(Math.PI / 2)), -1, 1);
    }
}

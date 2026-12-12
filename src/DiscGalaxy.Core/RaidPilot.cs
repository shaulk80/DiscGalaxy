namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy on a raid (<see cref="RaidBehavior"/>). In a hold or a retreat it flies to its hold point, the hold
/// distance from the ship on its own side, bent around asteroids, other enemies and the ship; it brakes once it could not stop short
/// of the point any more, and there it holds with its nose on the ship. In a signal it brakes and turns its nose onto
/// the rush's lead point (<see cref="EnemyPilot.LeadPoint"/>, worked out for its top speed). In a rush it thrusts
/// at full and turns onto that lead point at its turn rate, bent around asteroids and other enemies only, so a dash late in the rush
/// leaves it behind. The way-finding and the turn are shared with the other pilots (<see cref="EnemyPilot"/>).
/// </summary>
public static class RaidPilot
{
    /// <summary>The hold point counts as reached within this share of the hold distance.</summary>
    private const double ArriveShare = 0.1;

    public static ShipInput Steer(Enemy enemy, RaidBehavior behavior, Surroundings around, double deltaSeconds)
    {
        var toLead = EnemyPilot.LeadPoint(enemy, around.Ship) - enemy.Position;
        switch (enemy.Raid.Phase)
        {
            case RaidPhase.Signal:
                return EnemyPilot.Turned(enemy, toLead, deltaSeconds) with { Brake = 1 };
            case RaidPhase.Rush:
                var way = EnemyPilot.Way(enemy, toLead, EnemyPilot.Obstacles(enemy, around), behavior.Clearance, 0, around);
                return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = 1 };
            default:
                return Held(enemy, behavior, around, deltaSeconds);
        }
    }

    /// <summary>Pixels from the hold point that count as there.</summary>
    public static double HoldRadius(RaidBehavior behavior)
    {
        return behavior.HoldDistance * ArriveShare;
    }

    /// <summary>The hold distance from the ship, on the line from the ship to the enemy, kept inside the wall and off the asteroids and other enemies.</summary>
    public static Vec2 HoldPoint(Enemy enemy, RaidBehavior behavior, Surroundings around)
    {
        var fromShip = enemy.Position - around.Ship.Position;
        var distance = fromShip.Length;
        var away = distance > 0 ? fromShip * (1 / distance) : Vec2.FromAngle(enemy.Motion.Heading + Math.PI);
        return EnemyPilot.Clear(enemy, behavior.Clearance, around.Ship.Position + (away * behavior.HoldDistance), around);
    }

    private static ShipInput Held(Enemy enemy, RaidBehavior behavior, Surroundings around, double deltaSeconds)
    {
        var toPoint = HoldPoint(enemy, behavior, around) - enemy.Position;
        var distance = toPoint.Length;
        var closingSpeed = distance > 0 ? (enemy.Velocity - around.Ship.Velocity).Dot(toPoint) / distance : 0;
        var holdRadius = HoldRadius(behavior);
        if (distance <= holdRadius)
        {
            var toShip = around.Ship.Position - enemy.Position;
            return EnemyPilot.Turned(enemy, toShip, deltaSeconds) with { Brake = closingSpeed > 0 ? 1 : 0 };
        }

        var obstacles = EnemyPilot.Obstacles(enemy, around).Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
        var way = EnemyPilot.Way(enemy, toPoint, obstacles, behavior.Clearance, 0, around);
        var flies = Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone
            && EnemyPilot.StoppingDistance(enemy, closingSpeed) < distance - holdRadius;
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }
}

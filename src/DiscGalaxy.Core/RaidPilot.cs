namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy on a raid (<see cref="RaidBehavior"/>). In a hold, a regroup or a retreat it flies to its hold
/// point, the hold distance from the ship on its own side, bent around asteroids and the ship; once it could not stop
/// short of the point any more, it brakes and turns its nose onto the ship, and there it holds, nose on the ship,
/// keeping pace. In a signal it keeps pace with the ship and turns its nose onto the rush's lead point
/// (<see cref="EnemyPilot.LeadPoint"/>, worked out for its top speed). Keeping pace, it thrusts while the ship draws
/// away and brakes while it closes in, so a fleeing ship does not leave it behind unless it outruns it. In a rush it
/// thrusts at full and turns onto that lead point at its turn rate, bent around asteroids only, so a dash late in the
/// rush leaves it behind. The way-finding and the turn are shared with the other pilots (<see cref="EnemyPilot"/>).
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
                return Paced(EnemyPilot.Turned(enemy, toLead, deltaSeconds), enemy, around.Ship);
            case RaidPhase.Rush:
                var way = EnemyPilot.Way(enemy, toLead, EnemyPilot.Obstacles(enemy, around), behavior.Clearance, 0, around);
                return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = 1 };
            default:
                return Held(enemy, behavior, around, deltaSeconds);
        }
    }

    /// <summary>How fast the enemy closes in on the ship along the line between them; below 0 while the ship draws away.</summary>
    public static double ClosingSpeed(Enemy enemy, ShipState ship)
    {
        var toShip = ship.Position - enemy.Position;
        var distance = toShip.Length;
        return distance > 0 ? (enemy.Velocity - ship.Velocity).Dot(toShip) / distance : 0;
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
        var toShip = around.Ship.Position - enemy.Position;
        if (distance <= holdRadius)
        {
            return Paced(EnemyPilot.Turned(enemy, toShip, deltaSeconds), enemy, around.Ship);
        }

        var obstacles = EnemyPilot.Obstacles(enemy, around).Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
        var way = EnemyPilot.Way(enemy, toPoint, obstacles, behavior.Clearance, 0, around);
        var arriving = EnemyPilot.StoppingDistance(enemy, closingSpeed) >= distance - holdRadius;
        if (arriving)
        {
            return EnemyPilot.Turned(enemy, toShip, deltaSeconds) with { Brake = 1 };
        }

        var flies = Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone;
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>
    /// The turn, with thrust while the ship draws away and the nose points its way, and the brake while it closes in or
    /// while the nose still points away from it.
    /// </summary>
    private static ShipInput Paced(ShipInput turned, Enemy enemy, ShipState ship)
    {
        var closingSpeed = ClosingSpeed(enemy, ship);
        var facing = Math.Abs(EnemyPilot.Gap(enemy, ship.Position - enemy.Position)) < EnemyPilot.ThrustCone;
        var follows = closingSpeed < 0 && facing;
        return turned with { Thrust = follows ? 1 : 0, Brake = follows || closingSpeed == 0 ? 0 : 1 };
    }
}

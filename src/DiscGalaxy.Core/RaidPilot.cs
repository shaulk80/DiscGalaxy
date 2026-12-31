namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy that comes in to strike (<see cref="HoldPart"/>, <see cref="SignalPart"/>, <see cref="RushPart"/>,
/// <see cref="RetreatPart"/>): to its hold point and waiting there (<see cref="HoldAt"/>), through the warning
/// (<see cref="Signal"/>) and in the rush (<see cref="Rush"/>). Keeping pace with the ship, it thrusts while the ship
/// draws away and brakes while it closes in, so a fleeing ship does not leave it behind unless it outruns it. The
/// way-finding and the turn are shared with the other pilots (<see cref="EnemyPilot"/>).
/// </summary>
public static class RaidPilot
{
    /// <summary>The hold point counts as reached within this share of the hold distance.</summary>
    private const double ArriveShare = 0.1;

    /// <summary>
    /// Flies to the hold point (<see cref="HoldPoint"/>), bent around asteroids and the ship; once it could not stop
    /// short of the point any more, it brakes and turns its nose onto the ship, and there it keeps pace, nose on the ship.
    /// </summary>
    internal static ShipInput HoldAt(Enemy enemy, double holdDistance, double clearance, Surroundings around, double deltaSeconds)
    {
        var toPoint = HoldPoint(enemy, holdDistance, clearance, around) - enemy.Position;
        var distance = toPoint.Length;
        var closingSpeed = distance > 0 ? (enemy.Velocity - around.Ship.Velocity).Dot(toPoint) / distance : 0;
        var holdRadius = HoldRadius(holdDistance);
        var toShip = around.Ship.Position - enemy.Position;
        if (distance <= holdRadius)
        {
            return Paced(EnemyPilot.Turned(enemy, toShip, deltaSeconds), enemy, around.Ship);
        }

        var obstacles = EnemyPilot.Obstacles(enemy, around).Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
        var way = EnemyPilot.Way(enemy, toPoint, obstacles, clearance, 0, around);
        var arriving = EnemyPilot.StoppingDistance(enemy, closingSpeed) >= distance - holdRadius;
        if (arriving)
        {
            return EnemyPilot.Turned(enemy, toShip, deltaSeconds) with { Brake = 1 };
        }

        var flies = Math.Abs(EnemyPilot.Gap(enemy, way)) < EnemyPilot.ThrustCone;
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>Keeps pace with the ship and turns the nose onto the point where a rush would meet it.</summary>
    internal static ShipInput Signal(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return Paced(EnemyPilot.Turned(enemy, ToMeeting(enemy, around.Ship), deltaSeconds), enemy, around.Ship);
    }

    /// <summary>
    /// Thrusts at full and turns at its turn rate onto the point where it meets the ship, bent around asteroids only, so
    /// a dash late in the rush leaves it behind.
    /// </summary>
    internal static ShipInput Rush(Enemy enemy, double clearance, Surroundings around, double deltaSeconds)
    {
        var way = EnemyPilot.Way(enemy, ToMeeting(enemy, around.Ship), EnemyPilot.AttackObstacles(enemy, around), clearance, 0, around, leads: true);
        return EnemyPilot.Turned(enemy, way, deltaSeconds) with { Thrust = 1 };
    }

    /// <summary>How fast the enemy closes in on the ship along the line between them; below 0 while the ship draws away.</summary>
    public static double ClosingSpeed(Enemy enemy, ShipState ship)
    {
        var toShip = ship.Position - enemy.Position;
        var distance = toShip.Length;
        return distance > 0 ? (enemy.Velocity - ship.Velocity).Dot(toShip) / distance : 0;
    }

    /// <summary>Pixels from the hold point that count as there.</summary>
    public static double HoldRadius(double holdDistance)
    {
        return holdDistance * ArriveShare;
    }

    /// <summary>The hold distance from the ship, on the line from the ship to the enemy, kept inside the wall and off the asteroids and other enemies.</summary>
    public static Vec2 HoldPoint(Enemy enemy, double holdDistance, double clearance, Surroundings around)
    {
        var fromShip = enemy.Position - around.Ship.Position;
        var distance = fromShip.Length;
        var away = distance > 0 ? fromShip * (1 / distance) : Vec2.FromAngle(enemy.Motion.Heading + Math.PI);
        return EnemyPilot.Clear(enemy, clearance, around.Ship.Position + (away * holdDistance), around);
    }

    /// <summary>From the enemy to where it would meet the ship at its own top speed, whatever gun it has.</summary>
    private static Vec2 ToMeeting(Enemy enemy, ShipState ship)
    {
        return EnemyPilot.MeetingPoint(enemy, ship, enemy.Kind.Flight.MaxSpeed) - enemy.Position;
    }

    /// <summary>
    /// The turn, with thrust while the ship draws away and the nose points its way, and the brake while it closes in or
    /// while the nose still points away from it.
    /// </summary>
    internal static ShipInput Paced(ShipInput turned, Enemy enemy, ShipState ship)
    {
        var closingSpeed = ClosingSpeed(enemy, ship);
        var facing = Math.Abs(EnemyPilot.Gap(enemy, ship.Position - enemy.Position)) < EnemyPilot.ThrustCone;
        var follows = closingSpeed < 0 && facing;
        return turned with { Thrust = follows ? 1 : 0, Brake = follows || closingSpeed == 0 ? 0 : 1 };
    }
}

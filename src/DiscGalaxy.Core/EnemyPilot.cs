namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy toward the goal of its pass phase (<see cref="PassCycle.Goal"/>): the nose turns onto the way to
/// the goal, bent around asteroids (and around the player's ship, except in a run-in) and away from other enemies
/// (<see cref="Steering"/>); the engine thrusts while that way is ahead and brakes while it turns around, so the
/// turn stays tight. Coming in to the gathering point of a regroup, it brakes once it could not stop short of it any
/// more; there it stops thrusting, brakes while it still closes in, and points its nose where the ship's points. Its
/// gun winds up
/// only in a run-in, when the ship is in range and the lead point within the fire cone, so a turn or a dash during
/// the glow spoils the aim.
/// </summary>
public static class EnemyPilot
{
    /// <summary>While the way is more than this far off the nose, the enemy brakes and turns before it flies on.</summary>
    private const double ThrustCone = Math.PI / 2;

    /// <summary>It looks this many seconds of flight ahead for obstacles, plus its clearance.</summary>
    private const double LookaheadSeconds = 1;

    /// <summary>At the gathering point it stops within this share of the arrive radius.</summary>
    private const double HoldShare = 0.5;

    /// <summary>The flight input of one step toward the goal of its pass phase.</summary>
    public static ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var behavior = enemy.Kind.Behavior;
        var goal = PassCycle.Goal(enemy, around);
        var toGoal = goal - enemy.Position;
        var distance = toGoal.Length;
        var gathering = enemy.Pass.Phase == PassPhase.Regroup;
        var holdRadius = behavior.ArriveRadius * HoldShare;
        var closingSpeed = distance > 0 ? (enemy.Velocity - around.Ship.Velocity).Dot(toGoal) / distance : 0;
        if (gathering && distance <= holdRadius)
        {
            return Turned(enemy, Vec2.FromAngle(around.Ship.Heading), deltaSeconds) with { Brake = closingSpeed > 0 ? 1 : 0 };
        }

        var direction = distance > 0 ? toGoal * (1 / distance) : Vec2.FromAngle(enemy.Motion.Heading);
        var reach = Math.Min(distance, behavior.Clearance + (enemy.Velocity.Length * LookaheadSeconds));
        var avoid = Steering.Avoid(enemy.Position, direction, reach, Obstacles(enemy, around), behavior.Clearance);
        var apart = Steering.Apart(enemy.Position, Others(around), behavior.Spacing);
        var bent = direction + avoid + apart;
        var way = bent.Length > 1e-9 ? bent : direction;
        var stopping = closingSpeed > 0 ? closingSpeed * closingSpeed / (2 * enemy.Kind.Flight.BrakeDeceleration) : 0;
        var flies = Math.Abs(Gap(enemy, way)) < ThrustCone && !(gathering && stopping >= distance - holdRadius);
        return Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>True when a wind-up may start: in a run-in, the ship within the gun's range and the lead point within the fire cone.</summary>
    public static bool InReach(Enemy enemy, ShipState ship)
    {
        var distance = (ship.Position - enemy.Position).Length;
        return enemy.Pass.Phase == PassPhase.RunIn
            && distance <= enemy.Kind.Gun.Range
            && Math.Abs(Gap(enemy, LeadPoint(enemy, ship) - enemy.Position)) <= enemy.Kind.Behavior.FireCone;
    }

    /// <summary>
    /// Where a round fired now would meet the ship: the ship's position plus its velocity relative to the enemy (a
    /// round carries the enemy's velocity) over the round's flight time to the ship's present distance.
    /// </summary>
    public static Vec2 LeadPoint(Enemy enemy, ShipState ship)
    {
        var flightSeconds = (ship.Position - enemy.Position).Length / enemy.Kind.Gun.RoundSpeed;
        return ship.Position + ((ship.Velocity - enemy.Velocity) * flightSeconds);
    }

    /// <summary>Asteroids grown by the enemy's size, and in every phase but a run-in the player's ship as well.</summary>
    private static IEnumerable<Circle> Obstacles(Enemy enemy, Surroundings around)
    {
        var reach = enemy.Kind.HullShape.Reach;
        var asteroids = around.Arena.Asteroids.Select(asteroid => new Circle(asteroid.Shape.Center, asteroid.Radius + reach));
        return enemy.Pass.Phase == PassPhase.RunIn ? asteroids : asteroids.Append(new Circle(around.Ship.Position, reach));
    }

    /// <summary>The other unbroken enemies, as they were at the start of the step.</summary>
    private static IEnumerable<Vec2> Others(Surroundings around)
    {
        return around.Targets
            .Where((target, index) => index != around.Self && target is Enemy && !target.IsBroken)
            .Select(target => target.Position);
    }

    /// <summary>Turn input onto the direction, at most the turn rate, without swinging past it; no thrust or brake.</summary>
    private static ShipInput Turned(Enemy enemy, Vec2 direction, double deltaSeconds)
    {
        var gap = Gap(enemy, direction);
        var turnStep = enemy.Kind.Flight.TurnRate * deltaSeconds;
        var turn = turnStep > 0 ? Math.Clamp(gap / turnStep, -1, 1) : Math.Sign(gap);
        return ShipInput.None with { Turn = turn };
    }

    /// <summary>Radians from the nose to the direction, -pi to pi, positive clockwise on screen; 0 for no direction.</summary>
    private static double Gap(Enemy enemy, Vec2 direction)
    {
        return direction.Length > 0 ? Math.IEEERemainder(direction.Angle - enemy.Motion.Heading, Math.Tau) : 0;
    }
}

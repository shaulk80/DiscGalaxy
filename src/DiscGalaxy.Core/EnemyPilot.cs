namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy toward the goal of its pass phase (<see cref="PassCycle.Goal"/>): the nose turns onto the way to
/// the goal, bent around asteroids (and around the player's ship, except in a run-in) and away from other enemies
/// (<see cref="Steering"/>); the engine thrusts while that way is ahead and brakes while it turns around, so the
/// turn stays tight. Coming in to the gathering point of a regroup, it brakes once it could not stop short of it any
/// more; there it stops thrusting, brakes while it still closes in, and points its nose where the ship's points. Its
/// gun winds up only in a run-in, when the ship is in range and the lead point within the fire cone, so a turn or a
/// dash during the glow spoils the aim. The way-finding, aim and turn are shared with the
/// <see cref="StandoffPilot"/>.
/// </summary>
public static class EnemyPilot
{
    /// <summary>While the way is more than this far off the nose, the enemy brakes and turns before it flies on.</summary>
    internal const double ThrustCone = Math.PI / 2;

    /// <summary>It looks this many seconds of flight ahead for obstacles, plus its clearance.</summary>
    private const double LookaheadSeconds = 1;

    /// <summary>At the gathering point it stops within this share of the arrive radius.</summary>
    private const double HoldShare = 0.5;

    /// <summary>The flight input of one step toward the goal of its pass phase.</summary>
    public static ShipInput Steer(Enemy enemy, PassBehavior behavior, Surroundings around, double deltaSeconds)
    {
        var goal = PassCycle.Goal(enemy, behavior, around);
        var toGoal = goal - enemy.Position;
        var distance = toGoal.Length;
        var gathering = enemy.Pass.Phase == PassPhase.Regroup;
        var holdRadius = behavior.ArriveRadius * HoldShare;
        var closingSpeed = distance > 0 ? (enemy.Velocity - around.Ship.Velocity).Dot(toGoal) / distance : 0;
        if (gathering && distance <= holdRadius)
        {
            return Turned(enemy, Vec2.FromAngle(around.Ship.Heading), deltaSeconds) with { Brake = closingSpeed > 0 ? 1 : 0 };
        }

        var way = Way(enemy, toGoal, Obstacles(enemy, around), behavior.Clearance, behavior.Spacing, around);
        var flies = Math.Abs(Gap(enemy, way)) < ThrustCone && !(gathering && StoppingDistance(enemy, closingSpeed) >= distance - holdRadius);
        return Turned(enemy, way, deltaSeconds) with { Thrust = flies ? 1 : 0, Brake = flies ? 0 : 1 };
    }

    /// <summary>True when the ship is within the gun's range and the lead point within the fire cone of the nose.</summary>
    public static bool Aims(Enemy enemy, ShipState ship, double fireCone)
    {
        var distance = (ship.Position - enemy.Position).Length;
        return enemy.Kind.Gun is { } gun && distance <= gun.Range && Math.Abs(Gap(enemy, LeadPoint(enemy, ship) - enemy.Position)) <= fireCone;
    }

    /// <summary>
    /// Where a round fired now would meet the ship: the ship's position plus its velocity relative to the enemy (a
    /// round carries the enemy's velocity) over the round's flight time to the ship's present distance. For a kind
    /// without a gun, where it would meet the ship flying at its top speed (<see cref="EnemyKind.LeadSpeed"/>).
    /// </summary>
    public static Vec2 LeadPoint(Enemy enemy, ShipState ship)
    {
        var flightSeconds = (ship.Position - enemy.Position).Length / enemy.Kind.LeadSpeed;
        return ship.Position + ((ship.Velocity - enemy.Velocity) * flightSeconds);
    }

    /// <summary>
    /// The way toward the goal, bent around the obstacles on it (looking one second of flight plus the clearance
    /// ahead) and away from other enemies nearer than the spacing.
    /// </summary>
    /// <param name="obstacles">Circles that already include the enemy's own size.</param>
    internal static Vec2 Way(Enemy enemy, Vec2 toGoal, IEnumerable<Circle> obstacles, double clearance, double spacing, Surroundings around)
    {
        var distance = toGoal.Length;
        var direction = distance > 0 ? toGoal * (1 / distance) : Vec2.FromAngle(enemy.Motion.Heading);
        var reach = Math.Min(distance, clearance + (enemy.Velocity.Length * LookaheadSeconds));
        var avoid = Steering.Avoid(enemy.Position, direction, reach, obstacles, clearance);
        var apart = Steering.Apart(enemy.Position, Others(around), spacing);
        var bent = direction + avoid + apart;
        return bent.Length > 1e-9 ? bent : direction;
    }

    /// <summary>The asteroids, each grown by the enemy's size.</summary>
    internal static IEnumerable<Circle> Asteroids(Enemy enemy, ArenaLayout arena)
    {
        var reach = enemy.Kind.HullShape.Reach;
        return arena.Asteroids.Select(asteroid => new Circle(asteroid.Shape.Center, asteroid.Radius + reach));
    }

    /// <summary>
    /// The point, moved where the enemy's hull and clearance are inside the wall and clear of the asteroids: pulled in
    /// from the wall, then pushed straight out of each asteroid it is too near.
    /// </summary>
    internal static Vec2 Clear(Enemy enemy, double clearance, Vec2 point, ArenaLayout arena)
    {
        var margin = clearance + enemy.Kind.HullShape.Reach;
        var limit = Math.Max(0, arena.Radius - margin);
        var free = point.Length <= limit ? point : point * (limit / point.Length);
        foreach (var asteroid in arena.Asteroids)
        {
            var offset = free - asteroid.Shape.Center;
            var room = asteroid.Radius + margin;
            if (offset.Length < room)
            {
                // The data keeps asteroids off the arena center, so a point on one goes toward the center.
                var away = offset.Length > 0 ? offset * (1 / offset.Length) : asteroid.Shape.Center * (-1 / asteroid.Shape.Center.Length);
                free = asteroid.Shape.Center + (away * room);
            }
        }

        return free;
    }

    /// <summary>How far braking takes to bring the closing speed to nothing; 0 when it does not close in.</summary>
    internal static double StoppingDistance(Enemy enemy, double closingSpeed)
    {
        return closingSpeed > 0 ? closingSpeed * closingSpeed / (2 * enemy.Kind.Flight.BrakeDeceleration) : 0;
    }

    /// <summary>Turn input onto the direction, at most the turn rate, without swinging past it; no thrust or brake.</summary>
    internal static ShipInput Turned(Enemy enemy, Vec2 direction, double deltaSeconds)
    {
        var gap = Gap(enemy, direction);
        var turnStep = enemy.Kind.Flight.TurnRate * deltaSeconds;
        var turn = turnStep > 0 ? Math.Clamp(gap / turnStep, -1, 1) : Math.Sign(gap);
        return ShipInput.None with { Turn = turn };
    }

    /// <summary>Radians from the nose to the direction, -pi to pi, positive clockwise on screen; 0 for no direction.</summary>
    internal static double Gap(Enemy enemy, Vec2 direction)
    {
        return direction.Length > 0 ? Math.IEEERemainder(direction.Angle - enemy.Motion.Heading, Math.Tau) : 0;
    }

    /// <summary>Asteroids grown by the enemy's size, and in every phase but a run-in the player's ship as well.</summary>
    private static IEnumerable<Circle> Obstacles(Enemy enemy, Surroundings around)
    {
        var asteroids = Asteroids(enemy, around.Arena);
        return enemy.Pass.Phase == PassPhase.RunIn ? asteroids : asteroids.Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
    }

    /// <summary>The other unbroken enemies, as they were at the start of the step.</summary>
    private static IEnumerable<Vec2> Others(Surroundings around)
    {
        return around.Targets
            .Where((target, index) => index != around.Self && target is Enemy && !target.IsBroken)
            .Select(target => target.Position);
    }
}

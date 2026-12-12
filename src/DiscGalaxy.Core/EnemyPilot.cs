namespace DiscGalaxy.Core;

/// <summary>
/// Flies an enemy toward the goal of its pass phase (<see cref="PassCycle.Goal"/>): the nose turns onto the way to
/// the goal, bent around asteroids, around the hulls of other kinds of enemy (and around the player's ship, except
/// in a run-in) and away from its swarm mates (<see cref="Steering"/>); the engine thrusts while that way is ahead
/// and brakes while it turns around, so the turn stays tight. Coming in to the gathering point of a regroup, it brakes once it could not stop short of it any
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

        var way = Way(enemy, toGoal, PassObstacles(enemy, around), behavior.Clearance, behavior.Spacing, around);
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
    /// ahead) and away from enemies of its own kind nearer than the spacing.
    /// </summary>
    /// <param name="obstacles">Circles that already include the enemy's own size.</param>
    internal static Vec2 Way(Enemy enemy, Vec2 toGoal, IEnumerable<Circle> obstacles, double clearance, double spacing, Surroundings around)
    {
        var distance = toGoal.Length;
        var direction = distance > 0 ? toGoal * (1 / distance) : Vec2.FromAngle(enemy.Motion.Heading);
        var reach = Math.Min(distance, clearance + (enemy.Velocity.Length * LookaheadSeconds));
        var avoid = Steering.Avoid(enemy.Position, direction, reach, obstacles, clearance);
        var apart = Steering.Apart(enemy.Position, Mates(enemy, around), spacing);
        var bent = direction + avoid + apart;
        return bent.Length > 1e-9 ? bent : direction;
    }

    /// <summary>The asteroids, each grown by the enemy's size.</summary>
    private static IEnumerable<Circle> Asteroids(Enemy enemy, ArenaLayout arena)
    {
        var reach = enemy.Kind.HullShape.Reach;
        return arena.Asteroids.Select(asteroid => new Circle(asteroid.Shape.Center, asteroid.Radius + reach));
    }

    /// <summary>What every enemy steers around: the asteroids and the other enemies' hulls (<see cref="Ships"/>), grown by its size.</summary>
    internal static IEnumerable<Circle> Obstacles(Enemy enemy, Surroundings around)
    {
        return Asteroids(enemy, around.Arena).Concat(Ships(enemy, around));
    }

    /// <summary>
    /// The hulls of the other unbroken enemies, as they were at the start of the step, each grown by the enemy's size,
    /// so it steers around them as around asteroids. A kind that flies in passes leaves out its own kind: a swarm
    /// keeps apart by its spacing (<see cref="Way"/>), and its mates gather at one point.
    /// </summary>
    internal static IEnumerable<Circle> Ships(Enemy enemy, Surroundings around)
    {
        var reach = enemy.Kind.HullShape.Reach;
        var swarm = enemy.Kind.Passes is not null;
        return OtherEnemies(around)
            .Where(other => !(swarm && other.Kind.Id == enemy.Kind.Id))
            .Select(other => new Circle(other.Position, other.Shape.Radius + reach));
    }

    /// <summary>
    /// The point, moved where the enemy's hull and clearance are inside the wall and clear of the asteroids and the
    /// other enemies' hulls (<see cref="Obstacles"/>): pulled in from the wall, then pushed straight out of each
    /// obstacle it is too near, so a goal never lies where the enemy cannot get.
    /// </summary>
    internal static Vec2 Clear(Enemy enemy, double clearance, Vec2 point, Surroundings around)
    {
        var limit = Math.Max(0, around.Arena.Radius - clearance - enemy.Kind.HullShape.Reach);
        var free = point.Length <= limit ? point : point * (limit / point.Length);
        foreach (var obstacle in Obstacles(enemy, around))
        {
            var offset = free - obstacle.Center;
            var room = obstacle.Radius + clearance;
            if (offset.Length < room)
            {
                free = obstacle.Center + (Away(enemy, offset, obstacle.Center) * room);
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

    /// <summary>Asteroids and the other kinds of enemy, grown by the enemy's size, and in every phase but a run-in the player's ship as well.</summary>
    private static IEnumerable<Circle> PassObstacles(Enemy enemy, Surroundings around)
    {
        var obstacles = Obstacles(enemy, around);
        return enemy.Pass.Phase == PassPhase.RunIn ? obstacles : obstacles.Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach));
    }

    /// <summary>The other unbroken enemies of its own kind, as they were at the start of the step.</summary>
    private static IEnumerable<Vec2> Mates(Enemy enemy, Surroundings around)
    {
        return OtherEnemies(around).Where(other => other.Kind.Id == enemy.Kind.Id).Select(other => other.Position);
    }

    /// <summary>
    /// The unit vector along the offset from an obstacle's center; for a point on the center, toward the enemy, or
    /// toward its tail when the enemy is there too.
    /// </summary>
    private static Vec2 Away(Enemy enemy, Vec2 offset, Vec2 center)
    {
        if (offset.Length > 0)
        {
            return offset * (1 / offset.Length);
        }

        var toEnemy = enemy.Position - center;
        return toEnemy.Length > 0 ? toEnemy * (1 / toEnemy.Length) : Vec2.FromAngle(enemy.Motion.Heading + Math.PI);
    }

    /// <summary>The unbroken enemies but the moving one, as they were at the start of the step.</summary>
    private static IEnumerable<Enemy> OtherEnemies(Surroundings around)
    {
        return around.Targets
            .Select((target, index) => index == around.Self ? null : target as Enemy?)
            .OfType<Enemy>()
            .Where(other => !other.IsBroken);
    }
}

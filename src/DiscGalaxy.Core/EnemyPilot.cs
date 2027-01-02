namespace DiscGalaxy.Core;

/// <summary>
/// What the enemy pilots share (<see cref="PassPilot"/>, <see cref="StandoffPilot"/>, <see cref="RaidPilot"/>): the aim
/// of a fixed gun at a moving ship, the way toward a goal, bent around asteroids, against the pull of a planet or a star and sideways off swarm mates
/// (<see cref="Steering"/>), and the turn onto it. Other enemies are flown through (decision 0025); only goals are
/// kept off them. A gun winds up only with the ship in range and the lead point within the fire cone, so a turn or a
/// dash during the glow spoils the aim.
/// </summary>
public static class EnemyPilot
{
    /// <summary>While the way is more than this far off the nose, the enemy brakes and turns before it flies on.</summary>
    internal const double ThrustCone = Math.PI / 2;

    /// <summary>It looks this many seconds of flight ahead for obstacles, plus its clearance.</summary>
    private const double LookaheadSeconds = 1;

    /// <summary>The same for mines: a slow ship needs longer to turn aside, and a mine is worse than a bump.</summary>
    private const double MineLookaheadSeconds = 2;

    /// <summary>True when the ship is within the gun's range and the lead point within the fire cone of the nose.</summary>
    public static bool Aims(Enemy enemy, ShipState ship, double fireCone)
    {
        var distance = (ship.Position - enemy.Position).Length;
        return enemy.Kind.Gun is { } gun && distance <= gun.Range && Math.Abs(Gap(enemy, LeadPoint(enemy, ship) - enemy.Position)) <= fireCone;
    }

    /// <summary>
    /// Where a round fired now would meet the ship (<see cref="MeetingPoint"/>; a round carries the enemy's velocity).
    /// For a kind without a gun, where the enemy itself would meet it at its top speed (<see cref="EnemyKind.LeadSpeed"/>).
    /// </summary>
    public static Vec2 LeadPoint(Enemy enemy, ShipState ship)
    {
        return MeetingPoint(enemy, ship, enemy.Kind.LeadSpeed);
    }

    /// <summary>
    /// Where something that flies from the enemy at the speed would meet the ship: the ship's position plus its velocity
    /// relative to the enemy over the flight time to the ship's present distance. An enemy that leads less
    /// (<see cref="EnemyKind.AimLead"/>) counts only that share of the ship's velocity, and its whole own.
    /// </summary>
    internal static Vec2 MeetingPoint(Enemy enemy, ShipState ship, double speed)
    {
        var flightSeconds = (ship.Position - enemy.Position).Length / speed;
        return ship.Position + (((ship.Velocity * enemy.Kind.AimLead) - enemy.Velocity) * flightSeconds);
    }

    /// <summary>
    /// The way toward the goal, bent around the obstacles on it (looking one second of flight plus the clearance
    /// ahead) and sideways off enemies of its own kind nearer than the spacing (<see cref="Steering.Aside"/>). A planet
    /// or a star's heat in between is flown round (<see cref="Steering.Round"/>); where it makes the enemy fall, the way leads against the fall, as a swimmer's against a current; and when it is too near, nothing but a low point it aims at leads it down (<see cref="Steering.Level"/>).
    /// Last, a way that would set off a mine it avoids turns to the nearest one that does not (<see cref="Steering.Clear"/>).
    /// </summary>
    /// <param name="leads">True when the goal is a point it aims at (<see cref="MeetingPoint"/>), which counts in its fall already.</param>
    internal static Vec2 Way(Enemy enemy, Vec2 toGoal, WayObstacles obstacles, double clearance, double spacing, Surroundings around, bool leads = false)
    {
        var distance = toGoal.Length;
        var straight = distance > 0 ? toGoal * (1 / distance) : Vec2.FromAngle(enemy.Motion.Heading);
        var hazard = around.Arena.Hazard;
        var room = (hazard?.Zone.Radius ?? 0) + enemy.Kind.HullShape.Reach + clearance;
        var direction = hazard is { } large ? Steering.Round(enemy.Position, straight, distance, large.Below(enemy.Position + toGoal), room, enemy.Velocity) : straight;
        var reach = Math.Min(distance, clearance + (enemy.Velocity.Length * LookaheadSeconds));
        var avoid = Steering.Avoid(enemy.Position, direction, reach, obstacles.Solid, clearance);
        var aside = Steering.Aside(enemy.Position, direction, Mates(enemy, around), spacing);
        var against = leads ? Vec2.Zero : enemy.Motion.Fall * (-1 / enemy.Kind.Flight.MaxSpeed);
        var bent = direction + avoid + aside + against;
        var way = hazard is { } near ? Steering.Level(enemy.Position, bent, leads ? direction : null, near.Zone.Center, room) : bent;
        var ahead = Math.Min(distance, clearance + (enemy.Velocity.Length * MineLookaheadSeconds));
        return Steering.Clear(enemy.Position, way.Length > 1e-9 ? way : direction, enemy.Velocity, ahead, obstacles, clearance);
    }

    /// <summary>
    /// What every enemy steers around: the arena's obstacles, each grown by its size, and the ship's armed mines if it avoids them (<see cref="MineWatch"/>). Other enemies are not among them: enemies fly
    /// through each other (decision 0025), and only their goals are kept off each other (<see cref="Clear"/>).
    /// </summary>
    internal static WayObstacles Obstacles(Enemy enemy, Surroundings around)
    {
        var reach = enemy.Kind.HullShape.Reach;
        return new WayObstacles(around.Arena.Detours.Select(obstacle => obstacle with { Radius = obstacle.Radius + reach }), MineWatch.Rooms(enemy, around));
    }

    /// <summary>
    /// What an enemy that flies at the ship to attack steers around: the obstacles but for the ship's mines, the planet and the star. Mines stay an answer to an attack (decision 0078), and a ship low over the surface would
    /// be out of its reach if it shied away from them; the way round them, the way up when it is too low and <see cref="HazardGuard"/> keep it from harm.
    /// </summary>
    internal static WayObstacles AttackObstacles(Enemy enemy, Surroundings around)
    {
        var reach = enemy.Kind.HullShape.Reach;
        return new WayObstacles(around.Arena.Rocks.Select(rock => rock with { Radius = rock.Radius + reach }), []);
    }

    /// <summary>What an enemy that does not attack steers around: what every enemy does (<see cref="Obstacles"/>), and the player's ship, grown by the enemy's size.</summary>
    internal static WayObstacles ShipAndObstacles(Enemy enemy, Surroundings around)
    {
        var obstacles = Obstacles(enemy, around);
        return obstacles with { Solid = obstacles.Solid.Append(new Circle(around.Ship.Position, enemy.Kind.HullShape.Reach)) };
    }

    /// <summary>
    /// The hulls of the other unbroken enemies, as they were at the start of the step, each grown by the enemy's size,
    /// so no goal lies on one. A kind that flies in a swarm leaves out its own kind: its mates gather at one point.
    /// </summary>
    private static IEnumerable<Circle> Ships(Enemy enemy, Surroundings around)
    {
        var reach = enemy.Kind.HullShape.Reach;
        var swarm = enemy.Kind.FliesInSwarm;
        return OtherEnemies(around)
            .Where(other => !(swarm && other.Kind.Id == enemy.Kind.Id))
            .Select(other => new Circle(other.Position, other.Shape.Radius + reach));
    }

    /// <summary>
    /// The point, moved where the enemy's hull and clearance are inside the wall and clear of the asteroids, the mines it avoids and the
    /// other enemies' hulls (<see cref="Ships"/>): pulled in from the wall, then pushed straight out of each
    /// obstacle it is too near, so a goal never lies where the enemy cannot get or where another enemy sits.
    /// </summary>
    internal static Vec2 Clear(Enemy enemy, double clearance, Vec2 point, Surroundings around)
    {
        var limit = Math.Max(0, around.Arena.Radius - clearance - enemy.Kind.HullShape.Reach);
        var free = point.Length <= limit ? point : point * (limit / point.Length);
        var obstacles = Obstacles(enemy, around);
        foreach (var obstacle in obstacles.Solid.Concat(obstacles.Mines).Concat(Ships(enemy, around)))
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

    /// <summary>True in the last part of the gun's wind-up and through its burst, when an enemy that warns with its line no longer turns.</summary>
    /// <param name="steady">Seconds before the burst from which on it does not turn.</param>
    internal static bool IsSteady(Enemy enemy, double steady)
    {
        return enemy.Gun.Firing || enemy.Gun.WindUp >= (enemy.Kind.Gun?.WindUp ?? 0) - steady;
    }

    /// <summary>Radians from the nose to the direction, -pi to pi, positive clockwise on screen; 0 for no direction.</summary>
    internal static double Gap(Enemy enemy, Vec2 direction)
    {
        return direction.Length > 0 ? Math.IEEERemainder(direction.Angle - enemy.Motion.Heading, Math.Tau) : 0;
    }

    /// <summary>The other unbroken enemies of its own kind, as they were at the start of the step.</summary>
    internal static IEnumerable<Vec2> Mates(Enemy enemy, Surroundings around)
    {
        return OtherEnemies(around).Where(other => other.Kind.Id == enemy.Kind.Id).Select(other => other.Position);
    }

    /// <summary>
    /// Strafe input, -1 (left) to 1 (right), that slides an enemy sideways off its mates nearer than the
    /// spacing (<see cref="Steering.Aside"/>, across the nose), so mates that hold do not stack into one sprite.
    /// </summary>
    internal static double SideStep(Enemy enemy, double spacing, Surroundings around)
    {
        var nose = Vec2.FromAngle(enemy.Motion.Heading);
        var aside = Steering.Aside(enemy.Position, nose, Mates(enemy, around), spacing);
        return Math.Clamp(aside.Dot(nose.Rotated(Math.PI / 2)), -1, 1);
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

namespace DiscGalaxy.Core;

/// <summary>
/// An enemy ship during a fight (decision 0011). Each step its pilot (<see cref="EnemyPilot"/>) gives it the same
/// <see cref="ShipInput"/> the keyboard gives the player, and it flies by the player's flight model
/// (<see cref="ShipMotion"/>) on its own values, bouncing off the wall and the asteroids. Its gun is fixed along the
/// nose: the nose glows through the wind-up, then the burst flies where the nose points.
/// </summary>
/// <param name="Hull">Hull points left.</param>
public readonly record struct Enemy(EnemyKind Kind, ShipState Motion, double Hull, GunState Gun = default) : ITarget
{
    /// <summary>At rest at the position, nose toward the arena center, where the player's ship starts.</summary>
    public static Enemy Start(EnemyKind kind, Vec2 position)
    {
        var heading = position.Length > 0 ? (position * -1).Angle : 0;
        return new Enemy(kind, new ShipState(position, Vec2.Zero, heading), kind.HullPoints);
    }

    public Vec2 Position => Motion.Position;

    public Vec2 Velocity => Motion.Velocity;

    public Circle Shape => new(Motion.Position, Kind.HullShape.Reach);

    public double FullHull => Kind.HullPoints;

    public bool IsBroken => Hull <= 0;

    public double Condition => Math.Max(0, Hull) / Kind.HullPoints;

    /// <summary>The nose's glow: the wind-up so far, and full while the burst is fired.</summary>
    public double WindUpFraction => Gun.Firing ? 1 : Math.Clamp(Gun.WindUp / Kind.Gun.WindUp, 0, 1);

    public ITarget Moved(ShipState ship, ArenaLayout arena, double seconds, double deltaSeconds)
    {
        if (IsBroken)
        {
            return this;
        }

        var input = EnemyPilot.Steer(this, ship, deltaSeconds);
        var flown = ShipMotion.Step(Motion, input, false, Kind.Flight, deltaSeconds);
        return this with { Motion = ArenaCollisions.Resolve(flown, Kind.HullShape, arena) };
    }

    public TargetShot Aimed(ShipState ship, double deltaSeconds)
    {
        if (IsBroken)
        {
            return new TargetShot(this, null);
        }

        var muzzle = new Muzzle(Motion.Position, Vec2.FromAngle(Motion.Heading), Motion.Velocity);
        var step = Gun.Step(Kind.Gun, EnemyPilot.InReach(this, ship), muzzle, deltaSeconds);
        return new TargetShot(this with { Gun = step.Gun }, step.Round);
    }

    public ITarget Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }

    public ITarget Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this with { Motion = Motion with { Position = Motion.Position + shift, Velocity = Motion.Velocity + velocityChange } };
    }
}

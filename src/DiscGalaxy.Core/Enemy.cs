namespace DiscGalaxy.Core;

/// <summary>
/// An enemy ship during a fight (decisions 0011, 0013). Each step its behavior (<see cref="EnemyKind.Behavior"/>)
/// moves its own state on and gives it the same <see cref="ShipInput"/> the keyboard gives the player; it flies by
/// the player's flight model (<see cref="ShipMotion"/>) on its own values, bouncing off the wall and the asteroids.
/// Its gun is fixed along the nose: the nose glows through the wind-up, then the burst flies where the nose points.
/// Shots, blasts and bumps meet its hull outline; a shield over its nose (<see cref="EnemyKind.FrontShield"/>) stops
/// shots from the front first and takes the blasts in front.
/// </summary>
/// <param name="Hull">Hull points left.</param>
/// <param name="Pass">Where it is in its pass cycle, for a kind that attacks in passes; a fight starts with a run-in.</param>
public readonly record struct Enemy(EnemyKind Kind, ShipState Motion, double Hull, GunState Gun = default, PassState Pass = default) : ITarget
{
    /// <summary>At rest at the position, nose toward the arena center, where the player's ship starts.</summary>
    public static Enemy Start(EnemyKind kind, Vec2 position)
    {
        var heading = position.Length > 0 ? (position * -1).Angle : 0;
        return new Enemy(kind, new ShipState(position, Vec2.Zero, heading), kind.HullPoints);
    }

    public Vec2 Position => Motion.Position;

    public Vec2 Velocity => Motion.Velocity;

    /// <summary>The circle through its farthest hull corner.</summary>
    public Circle Shape => new(Motion.Position, Kind.HullShape.Reach);

    /// <summary>The hull outline where it is now.</summary>
    public Polygon Outline => Kind.HullShape.Placed(Motion.Position, Motion.Heading);

    public double? Mass => Kind.Mass;

    public double FullHull => Kind.HullPoints;

    public bool IsBroken => Hull <= 0;

    public double Condition => Math.Max(0, Hull) / Kind.HullPoints;

    /// <summary>The nose's glow: the wind-up so far, and full while the burst is fired.</summary>
    public double WindUpFraction => Gun.Firing ? 1 : Math.Clamp(Gun.WindUp / Kind.Gun.WindUp, 0, 1);

    public ITarget Moved(Surroundings around, double deltaSeconds)
    {
        if (IsBroken || Kind.Behavior is not { } behavior)
        {
            return this;
        }

        var advanced = behavior.Advanced(this, around, deltaSeconds);
        var input = behavior.Steer(advanced, around, deltaSeconds);
        var flown = ShipMotion.Step(Motion, input, false, Kind.Flight, deltaSeconds);
        return advanced with { Motion = ArenaCollisions.Resolve(flown, Kind.HullShape, around.Arena) };
    }

    /// <summary>One step of the fixed gun; a round fired is noted in the pass state, which ends a run-in after the burst.</summary>
    public TargetShot Aimed(ShipState ship, double deltaSeconds)
    {
        if (IsBroken)
        {
            return new TargetShot(this, null);
        }

        var muzzle = new Muzzle(Motion.Position, Vec2.FromAngle(Motion.Heading), Motion.Velocity);
        var step = Gun.Step(Kind.Gun, Kind.Behavior?.MayFire(this, ship) ?? false, muzzle, deltaSeconds);
        var pass = step.Round is null ? Pass : Pass with { Fired = true };
        return new TargetShot(this with { Gun = step.Gun, Pass = pass }, step.Round);
    }

    public ITarget Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }

    public ITarget Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this with { Motion = Motion with { Position = Motion.Position + shift, Velocity = Motion.Velocity + velocityChange } };
    }

    /// <summary>The front shield's arc when the path meets it before the hull, otherwise the hull outline.</summary>
    public TargetContact? Meets(Segment path)
    {
        var hull = path.EntersAt(Outline);
        if (Kind.FrontShield?.Stops(path, Motion) is { } shield && (hull is null || shield <= hull))
        {
            return new TargetContact(shield, true);
        }

        return hull is { } fraction ? new TargetContact(fraction, false) : null;
    }

    public Vec2 NearestPoint(Vec2 point)
    {
        var outline = Outline;
        return outline.Contains(point) ? point : outline.NearestPoint(point);
    }

    public bool Guards(Vec2 point)
    {
        return Kind.FrontShield?.Covers(Motion, point) ?? false;
    }

    public HullContact? Contact(ShipState ship, Polygon hull)
    {
        return HullOverlap.Between(hull.Placed(ship.Position, ship.Heading), Outline);
    }
}

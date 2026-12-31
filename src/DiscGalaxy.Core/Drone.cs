namespace DiscGalaxy.Core;

/// <summary>
/// A practice drone during a fight: where it is now, the hull points it has left, and how far a bump from the
/// ship has knocked it off its lane (<see cref="Offset"/>, moving at <see cref="Drift"/>). A turret, a drone with a
/// gun, also has its gun's cycle (<see cref="Gun"/>).
/// </summary>
/// <param name="Velocity">Along the lane plus the drift of a knock, as of the last <see cref="At"/>.</param>
public readonly record struct Drone(DronePlacement Placement, Vec2 Position, double Hull, Vec2 Offset, Vec2 Drift, GunState Gun = default, Vec2 Velocity = default) : ITarget
{
    public static Drone Start(DronePlacement placement)
    {
        return new Drone(placement, placement.Start, placement.Hull, Vec2.Zero, Vec2.Zero, default, placement.VelocityAt(0));
    }

    public bool IsBroken => Hull <= 0;

    public double FullHull => Placement.Hull;

    public double Condition => Math.Max(0, Hull) / Placement.Hull;

    public Circle Shape => new(Position, Placement.Radius);

    public double? Mass => null;

    /// <summary>How far a turret's wind-up has come, 0 to 1; always 0 for a drone without a gun.</summary>
    public double WindUpFraction => Placement.Gun is { } gun ? Math.Clamp(Gun.WindUp / gun.WindUp, 0, 1) : 0;

    public double? ShotDamage => Placement.Gun?.Damage;

    public string? WindUpSound => Placement.Gun?.WindUpSound;

    public string? ShotSound => Placement.Gun?.Sound;

    /// <summary>One step of a turret's gun: within range it winds up, then fires one round at where the ship is.</summary>
    public TargetShot Aimed(ShipState ship, double deltaSeconds)
    {
        if (IsBroken || Placement.Gun is not { } gun)
        {
            return new TargetShot(this, null);
        }

        var offset = ship.Position - Position;
        var direction = offset.Length > 0 ? offset * (1 / offset.Length) : new Vec2(1, 0);
        var step = Gun.Step(gun, offset.Length <= gun.Range, new Muzzle(Position, direction, Vec2.Zero), deltaSeconds);
        return new TargetShot(this with { Gun = step.Gun }, step.Round, direction, step.OpensBurst);
    }

    /// <summary>Settles back toward the lane, follows the patrol and keeps clear of the asteroids and the wall.</summary>
    public ITarget Moved(Surroundings around, double deltaSeconds)
    {
        var recovered = Recovered(around.Arena.DroneKnock.Recovery, deltaSeconds).At(around.Seconds);
        return TargetCollisions.KeepClear(recovered, around.Arena);
    }

    /// <summary>The drone where its patrol puts it at that time of the fight, plus its knock offset.</summary>
    public Drone At(double seconds)
    {
        return this with { Position = Placement.PositionAt(seconds) + Offset, Velocity = Placement.VelocityAt(seconds) + Drift };
    }

    /// <summary>
    /// One step of settling back onto the lane: a critically damped spring pulls the offset to zero, so the drone
    /// slows, turns back and stops on its lane without swinging past it.
    /// </summary>
    public Drone Recovered(double recovery, double deltaSeconds)
    {
        var pull = (Offset * -(recovery * recovery)) - (Drift * (2 * recovery));
        var drift = Drift + (pull * deltaSeconds);
        return this with { Offset = Offset + (drift * deltaSeconds), Drift = drift };
    }

    /// <summary>Moved by the shift, off its lane, with the velocity change added to its drift.</summary>
    public Drone Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this with { Position = Position + shift, Offset = Offset + shift, Drift = Drift + velocityChange, Velocity = Velocity + velocityChange };
    }

    public Drone Damaged(double damage)
    {
        return this with { Hull = Math.Max(0, Hull - damage) };
    }

    /// <summary>A practice turret, or a practice drone for one without a gun.</summary>
    public DamageSource Source(ShipAttack attack)
    {
        return new DamageSource(Placement.Gun is null ? RosterShip.Drone : RosterShip.Turret, null, attack);
    }

    public TargetContact? Meets(Segment path)
    {
        return path.EntersAt(Shape) is { } fraction ? new TargetContact(fraction, false) : null;
    }

    public Vec2 NearestPoint(Vec2 point)
    {
        return Shape.NearestPoint(point);
    }

    /// <summary>A drone has no shield.</summary>
    public bool Guards(Vec2 point)
    {
        return false;
    }

    public HullContact? Contact(ShipState ship, Polygon hull)
    {
        return ArenaCollisions.CircleContact(ship, hull, Shape);
    }

    public HullContact? Contact(Circle piece)
    {
        return LooseDebris.CircleContact(Shape, piece);
    }

    ITarget ITarget.Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return Knocked(shift, velocityChange);
    }

    ITarget ITarget.Damaged(double damage)
    {
        return Damaged(damage);
    }
}

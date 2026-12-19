namespace DiscGalaxy.Core;

/// <summary>
/// An enemy ship during a fight (decisions 0011, 0013, 0014, 0041). Each step its behavior (<see cref="EnemyKind.Behavior"/>)
/// moves its own state on and gives it the same <see cref="ShipInput"/> the keyboard gives the player; it flies by
/// the player's flight model (<see cref="ShipMotion"/>) on its own values, bouncing off the wall and the asteroids.
/// Its gun is fixed along the nose: the nose glows through the wind-up, then the burst flies where the nose points.
/// Shots, blasts and bumps meet its hull outline; a shield on the front of its hull (<see cref="EnemyKind.FrontShield"/>)
/// takes the shots that meet the hull there and the blasts whose nearest hull point lies there. A raider has no gun:
/// in a rush it strikes the ship at point-blank range with a discharge (<see cref="Strike"/>), and may repair itself
/// (<see cref="EnemyKind.Repair"/>).
/// </summary>
/// <param name="Hull">Hull points left.</param>
/// <param name="Pass">Where it is in its pass cycle, for a kind with the older <see cref="PassBehavior"/>; a fight starts with a run-in.</param>
/// <param name="Raid">Where it is in its raid cycle, for a raider; a fight starts with a hold.</param>
/// <param name="Repair">Its time since the last hit and the damage repairs cannot restore, for a kind that repairs.</param>
/// <param name="Phase">Where it is in its phases, for a kind built from phases; a fight starts in the first.</param>
public readonly record struct Enemy(EnemyKind Kind, ShipState Motion, double Hull, GunState Gun = default, PassState Pass = default, RaidState Raid = default, RepairState Repair = default, PhaseState Phase = default) : ITarget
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

    public GunParameters? GunData => Kind.Gun;

    /// <summary>The phase it is in (<see cref="Phase"/>); null for a kind with an older behavior.</summary>
    public EnemyPhase? CurrentPhase => Kind.Phases is { Count: > 0 } phases ? phases[Phase.Index] : null;

    public bool IsBroken => Hull <= 0;

    public double Condition => Math.Max(0, Hull) / Kind.HullPoints;

    /// <summary>The nose's glow: the wind-up so far, and full while the burst is fired; for a raider, its signal, and full through the rush.</summary>
    public double WindUpFraction
    {
        get
        {
            var signal = Kind.Raid?.SignalFraction(Raid) ?? CurrentPhase?.Part?.Glow(Phase) ?? 0;
            if (Kind.Gun is not { } gun)
            {
                return signal;
            }

            return Gun.Firing ? 1 : Math.Max(signal, Math.Clamp(Gun.WindUp / gun.WindUp, 0, 1));
        }
    }

    /// <summary>True while it repairs itself: long enough without a hit, with damage that repairs can still restore.</summary>
    public bool Repairing => Kind.Repair is { } repair && !IsBroken && Repair.Repairing(Hull, FullHull, repair);

    public ITarget Moved(Surroundings around, double deltaSeconds)
    {
        if (IsBroken || Kind.Behavior is not { } behavior)
        {
            return this;
        }

        var advanced = behavior.Advanced(Mended(deltaSeconds), around, deltaSeconds);
        var input = behavior.Steer(advanced, around, deltaSeconds);
        var flown = ShipMotion.Step(Motion, input, false, Kind.Flight, deltaSeconds);
        return advanced with { Motion = ArenaCollisions.Resolve(flown, Kind.HullShape, around.Arena) };
    }

    /// <summary>One step of the fixed gun; a round fired is noted in the phase, which ends a run-in after the burst.</summary>
    public TargetShot Aimed(ShipState ship, double deltaSeconds)
    {
        if (IsBroken || Kind.Gun is not { } gun)
        {
            return new TargetShot(this, null);
        }

        var muzzle = new Muzzle(Motion.Position, Vec2.FromAngle(Motion.Heading), Motion.Velocity);
        var step = Gun.Step(gun, Kind.Behavior?.MayFire(this, ship) ?? false, muzzle, deltaSeconds);
        var aimed = this with { Gun = step.Gun };
        if (step.Round is not null)
        {
            aimed = aimed with { Pass = Pass with { Fired = true }, Phase = Phase with { Fired = true } };
        }

        return new TargetShot(aimed, step.Round, muzzle.Direction, step.OpensBurst);
    }

    /// <summary>Takes the damage off the hull; for a kind that repairs, the calm starts again and part of the damage stays for good.</summary>
    public ITarget Damaged(double damage)
    {
        var hull = Math.Max(0, Hull - damage);
        var repair = Kind.Repair is { } parameters ? Repair.Hit(Hull - hull, parameters) : Repair;
        return this with { Hull = hull, Repair = repair };
    }

    public DamageSource Source(ShipAttack attack)
    {
        return new DamageSource(RosterShip.Enemy, Kind, attack);
    }

    /// <summary>
    /// A rushing raider discharges once the ship's hull comes within its strike radius
    /// (<see cref="RaidBehavior.StrikeRadius"/>, from its center): the strike hits the hull point nearest it, and the
    /// rush ends in a retreat. Any other enemy, or a raider in another phase, does not strike.
    /// </summary>
    public TargetStrike Strike(Surroundings around, Polygon hull)
    {
        if (IsBroken)
        {
            return new TargetStrike(this, null);
        }

        if (CurrentPhase?.Rush is { } rush && Discharge(around.Ship, hull, rush.StrikeRadius, rush.StrikeDamage) is { } strike)
        {
            return new TargetStrike(new PhaseRunner(Kind.Phases!).After(this, PhaseOutcome.Success, around), strike);
        }

        if (Raid.Phase == RaidPhase.Rush && Kind.Raid is { } raid && Discharge(around.Ship, hull, raid.StrikeRadius, raid.StrikeDamage) is { } oldStrike)
        {
            return new TargetStrike(this with { Raid = RaidState.Begin(RaidPhase.Retreat) }, oldStrike);
        }

        return new TargetStrike(this, null);
    }

    /// <summary>The strike at the hull point nearest the enemy's center; null while that point is beyond the radius.</summary>
    private StrikeHit? Discharge(ShipState ship, Polygon hull, double radius, double damage)
    {
        var placed = hull.Placed(ship.Position, ship.Heading);
        var nearest = placed.Contains(Position) ? Position : placed.NearestPoint(Position);
        return (nearest - Position).Length > radius ? null : new StrikeHit(Position, nearest, damage);
    }

    public ITarget Knocked(Vec2 shift, Vec2 velocityChange)
    {
        return this with { Motion = Motion with { Position = Motion.Position + shift, Velocity = Motion.Velocity + velocityChange } };
    }

    /// <summary>Where the path meets the hull outline; shielded when that point lies in the front shield's part of the hull.</summary>
    public TargetContact? Meets(Segment path)
    {
        if (path.EntersAt(Outline) is not { } fraction)
        {
            return null;
        }

        return new TargetContact(fraction, Shields(path.PointAt(fraction)));
    }

    public Vec2 NearestPoint(Vec2 point)
    {
        var outline = Outline;
        return outline.Contains(point) ? point : outline.NearestPoint(point);
    }

    /// <summary>True when the hull point nearest the blast lies in the front shield's part of the hull.</summary>
    public bool Guards(Vec2 point)
    {
        return Shields(NearestPoint(point));
    }

    public HullContact? Contact(ShipState ship, Polygon hull)
    {
        return HullOverlap.Between(hull.Placed(ship.Position, ship.Heading), Outline);
    }

    /// <summary>True when the hull point lies in the front shield's part of the hull, seen from the center.</summary>
    private bool Shields(Vec2 hullPoint)
    {
        return Kind.FrontShield?.Covers(Motion, hullPoint) ?? false;
    }

    /// <summary>One step of self-repair, for a kind that repairs: the calm grows, and once it lasted the delay the hull comes back.</summary>
    private Enemy Mended(double deltaSeconds)
    {
        if (Kind.Repair is not { } repair)
        {
            return this;
        }

        var calmer = Repair with { Calm = Repair.Calm + deltaSeconds };
        return this with { Hull = calmer.Repaired(Hull, FullHull, repair, deltaSeconds), Repair = calmer };
    }
}

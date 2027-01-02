namespace DiscGalaxy.Core;

/// <summary>
/// An enemy ship during a fight (decisions 0011, 0013, 0014, 0041). Each step its behavior (<see cref="EnemyKind.Behavior"/>)
/// moves its phase on and gives it the same <see cref="ShipInput"/> the keyboard gives the player; it flies by
/// the player's flight model (<see cref="ShipMotion"/>) on its own values, bouncing off the wall and the asteroids. A
/// planet pulls it with its own share of the gravity (<see cref="EnemyKind.GravityShare"/>) and hurts it on impact as it hurts the ship; so does a star, which burns it instead (<see cref="Burning"/>).
/// Its gun is fixed along the nose: the nose glows through the wind-up, then the burst flies where the nose points.
/// A mortar (<see cref="EnemyKind.Mortar"/>), a missile launcher (<see cref="EnemyKind.Launcher"/>) or a mine layer
/// (<see cref="EnemyKind.Layer"/>) warns with the same glow and fires its salvo wherever the nose points; a thrower
/// (<see cref="EnemyKind.Thrower"/>) throws along the nose, as a gun fires.
/// Shots, blasts and bumps meet its hull outline; a shield on the front of its hull (<see cref="EnemyKind.FrontShield"/>)
/// takes the shots that meet the hull there and the blasts whose nearest hull point lies there. In a rush it strikes
/// the ship at point-blank range with a discharge (<see cref="Strike"/>), and it may repair itself
/// (<see cref="EnemyKind.Repair"/>) or be repaired by another through a link (<see cref="Mending"/>). A cloak
/// (<see cref="EnemyKind.Cloak"/>) may hide it between its attacks.
/// </summary>
/// <param name="Hull">Hull points left.</param>
/// <param name="Repair">Its time since the last hit and the damage repairs cannot restore, for a kind that repairs.</param>
/// <param name="Phase">Where it is in its phases; a fight starts in the first.</param>
/// <param name="Cloak">Its cloak, for a kind that has one; a fight starts with it off and ready.</param>
/// <param name="Turn">Whether it has to wait with its attack for another kind (<see cref="EnemyKind.TurnWait"/>).</param>
public readonly record struct Enemy(EnemyKind Kind, ShipState Motion, double Hull, GunState Gun = default, RepairState Repair = default, PhaseState Phase = default, CloakState Cloak = default, TurnState Turn = default) : ITarget
{
    /// <summary>At rest at the position, nose toward the place where the player's ship starts.</summary>
    /// <param name="shipStart">That place (<see cref="ArenaLayout.ShipStart"/>); left out, the arena center.</param>
    public static Enemy Start(EnemyKind kind, Vec2 position, Vec2 shipStart = default)
    {
        var toShip = shipStart - position;
        var heading = toShip.Length > 0 ? toShip.Angle : 0;
        return new Enemy(kind, new ShipState(position, Vec2.Zero, heading), kind.HullPoints);
    }

    public Vec2 Position => Motion.Position;

    public Vec2 Velocity => Motion.Velocity;

    /// <summary>The circle through its farthest hull corner.</summary>
    public Circle Shape => new(Motion.Position, Kind.HullShape.Reach);

    /// <summary>Where its salvo leaves and its hull glows through the wind-up: its mortar's or mine layer's muzzle (<see cref="IFiringCycle.Muzzle"/>) as the hull lies now, or its center.</summary>
    public Vec2 MuzzlePoint => Kind.FiringCycle?.Muzzle is { } muzzle ? Position + muzzle.Point.Rotated(Motion.Heading) : Position;

    /// <summary>Straight ahead of its center on the circle around it: where its thrower's branch leaves.</summary>
    public Vec2 NosePoint => Position + (Vec2.FromAngle(Motion.Heading) * Shape.Radius);

    /// <summary>The hull outline where it is now.</summary>
    public Polygon Outline => Kind.HullShape.Placed(Motion.Position, Motion.Heading);

    public double? Mass => Kind.Mass;

    public double FullHull => Kind.HullPoints;

    public double? ShotDamage => Kind.Gun?.Damage ?? Kind.Mortar?.Damage ?? Kind.Launcher?.Damage ?? Kind.Layer?.Damage ?? Kind.Thrower?.Damage;

    public string? WindUpSound => Kind.FiringCycle?.WindUpSound;

    public string? ShotSound => Kind.FiringCycle?.Sound;

    /// <summary>The phase it is in (<see cref="Phase"/>).</summary>
    public EnemyPhase CurrentPhase => Kind.Phases[Phase.Index];

    public bool IsBroken => Hull <= 0;

    public bool IsCloaked => Cloak.On && !IsBroken;

    /// <summary>Where it is about to land, while it marks a spot to teleport to (<see cref="TeleportPart"/>); null otherwise and once it is broken.</summary>
    public TeleportMark? Mark => !IsBroken && Phase.Jump is { Spot: { } spot } jump
        ? new TeleportMark(new Circle(spot, Shape.Radius), Math.Clamp(Phase.Seconds / jump.MarkSeconds, 0, 1))
        : null;

    public bool ShakesLocks => Phase.Jump.Landed || (IsCloaked && Kind.Cloak?.Evade is not null);

    public double Condition => Math.Max(0, Hull) / Kind.HullPoints;

    /// <summary>Its glow: the wind-up of its gun, mortar, launcher, mine layer or thrower so far, and full while the burst is fired; or its phase's own warning (<see cref="IPhasePart.Glow"/>).</summary>
    public double WindUpFraction
    {
        get
        {
            var signal = CurrentPhase.Part?.Glow(Phase) ?? 0;
            if (Kind.FiringCycle is not { } cycle)
            {
                return signal;
            }

            return Gun.Firing ? 1 : Math.Max(signal, Math.Clamp(Gun.WindUp / cycle.WindUp, 0, 1));
        }
    }

    /// <summary>True while it repairs itself: long enough without a hit, with damage that repairs can still restore.</summary>
    public bool Repairing => Kind.Repair is { } repair && !IsBroken && Repair.Repairing(Hull, FullHull, repair);

    /// <summary>Hull points that repairs, its own or a mender's (<see cref="Mending"/>), can still bring back; 0 for a broken one and a kind without them.</summary>
    public double Restorable => Kind.Repair is null || IsBroken ? 0 : Repair.Restorable(Hull, FullHull);

    public ITarget Moved(Surroundings around, double deltaSeconds)
    {
        return Flown(around, deltaSeconds).Target;
    }

    public TargetFlight Flown(Surroundings around, double deltaSeconds)
    {
        if (IsBroken)
        {
            return new TargetFlight(this);
        }

        var behavior = Kind.Behavior;
        var looking = this with { Turn = TurnState.Seen(this, around) };
        var advanced = behavior.Advanced(Mending.Restored(looking.Repaired(deltaSeconds), around, deltaSeconds), around, deltaSeconds).CloakStepped(around, deltaSeconds);
        var kicked = behavior.Kicked(advanced, around);
        var motion = HazardGuard.IsCrashing(kicked, Kind, around.Arena) ? advanced.Motion : kicked;
        var input = HazardGuard.Guarded(motion, behavior.Steer(advanced, around, deltaSeconds), Kind, around, deltaSeconds);
        var pull = around.Arena.PullAt(motion.Position).Shared(Kind.GravityShare);
        var flown = ShipMotion.Step(motion, input, advanced.IsCloaked && input.Thrust > 0, Kind.Cloak?.Boosted(Kind.Flight) ?? Kind.Flight, deltaSeconds, pull: pull);
        return (advanced with { Motion = flown }).Landed(around.Arena);
    }

    /// <summary>One step of its weapon, if it has one; the start of a wind-up puts its cloak out, so the whole warning shows.</summary>
    public TargetShot Aimed(ShipState ship, double deltaSeconds)
    {
        var shot = TurnStepped(ship, deltaSeconds).WeaponStepped(ship, deltaSeconds);
        return IsCloaked && shot.Target is Enemy stepped ? shot with { Target = stepped.Uncloaked() } : shot;
    }

    /// <summary>Counts the step its weapon is ready to warn but waits for its turn (<see cref="TurnState"/>); once it warns, the next attack has a whole wait again.</summary>
    private Enemy TurnStepped(ShipState ship, double deltaSeconds)
    {
        if (IsBroken || Kind.TurnWait <= 0 || Kind.FiringCycle is null)
        {
            return this;
        }

        if (Gun.Signaling)
        {
            return this with { Turn = Turn.Started() };
        }

        var due = Gun.Cooldown <= 0 && Kind.Behavior.MayFire(this, ship);
        return due && Turn.MustWait(Kind) ? this with { Turn = Turn.Waited(deltaSeconds) } : this;
    }

    /// <summary>True when its weapon may start a wind-up at the ship: its phase says so and it does not wait for its turn.</summary>
    private bool MayStart(ShipState ship)
    {
        return !Turn.Waiting && Kind.Behavior.MayFire(this, ship);
    }

    /// <summary>One step of the mortar, the launcher, the mine layer, the thrower or the fixed gun; a round fired is noted in the phase, which ends a run-in after the burst.</summary>
    private TargetShot WeaponStepped(ShipState ship, double deltaSeconds)
    {
        if (!IsBroken && Kind.Mortar is { } mortar)
        {
            return Lobbed(mortar, ship, deltaSeconds);
        }

        if (!IsBroken && Kind.Launcher is { } launcher)
        {
            return Launched(launcher, ship, deltaSeconds);
        }

        if (!IsBroken && Kind.Layer is { } layer)
        {
            return Laid(layer, ship, deltaSeconds);
        }

        if (!IsBroken && Kind.Thrower is { } thrower)
        {
            return Thrown(thrower, ship, deltaSeconds);
        }

        if (IsBroken || Kind.Gun is not { } gun)
        {
            return new TargetShot(this, null);
        }

        var muzzle = new Muzzle(Motion.Position, Vec2.FromAngle(Motion.Heading), Motion.Velocity);
        var step = Gun.Step(gun, MayStart(ship), muzzle, deltaSeconds);
        var aimed = this with { Gun = step.Gun };
        if (step.Round is not null)
        {
            aimed = aimed with { Phase = Phase with { Fired = true } };
        }

        return new TargetShot(aimed, step.Round, muzzle.Direction, step.OpensBurst);
    }

    /// <summary>Takes the damage off the hull, which breaks its cloak (<see cref="CloakState.Hit"/>); for a kind that repairs, the calm starts again and part of the damage stays for good.</summary>
    public ITarget Damaged(double damage)
    {
        var hull = Math.Max(0, Hull - damage);
        var repair = Kind.Repair is { } parameters ? Repair.Hit(Hull - hull, parameters) : Repair;
        var cloak = Kind.Cloak is { } worn && hull < Hull ? Cloak.Hit(worn, Hull - hull) : Cloak;
        return this with { Hull = hull, Repair = repair, Cloak = cloak };
    }

    public DamageSource Source(ShipAttack attack)
    {
        return new DamageSource(RosterShip.Enemy, Kind, attack);
    }

    /// <summary>
    /// A rushing enemy discharges once the ship's hull comes within its strike radius
    /// (<see cref="RushPart.StrikeRadius"/>, from its center): the strike hits the hull point nearest it, and the rush
    /// ends at once, a success. An enemy in any other phase does not strike.
    /// </summary>
    public TargetStrike Strike(Surroundings around, Polygon hull)
    {
        if (IsBroken || CurrentPhase.Rush is not { } rush)
        {
            return new TargetStrike(this, null);
        }

        var placed = hull.Placed(around.Ship.Position, around.Ship.Heading);
        var nearest = placed.Contains(Position) ? Position : placed.NearestPoint(Position);
        if ((nearest - Position).Length > rush.StrikeRadius)
        {
            return new TargetStrike(this, null);
        }

        var struck = Kind.Behavior.After(this, PhaseOutcome.Success, around);
        return new TargetStrike(struck, new StrikeHit(Position, nearest, rush.StrikeDamage));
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

    public HullContact? Contact(Circle piece)
    {
        return ArenaCollisions.CircleContact(Motion, Kind.HullShape, piece);
    }

    /// <summary>
    /// The enemy where its flight has put it, clear of everything fixed in the arena; an impact on the planet hurts it as a
    /// shot does, unless its front shield covers the part of the hull that touched. Only the player's ship gets a slingshot's speed.
    /// </summary>
    private TargetFlight Landed(ArenaLayout arena)
    {
        var clear = this with { Motion = ArenaCollisions.Resolve(Motion, Kind.HullShape, arena) with { Boost = 0 } };
        if (PlanetLanding.ImpactOf(Motion, Kind.HullShape, arena) is not { } impact)
        {
            return new TargetFlight(clear);
        }

        var shielded = Shields(impact.Position);
        return new TargetFlight(shielded ? clear : clear.Damaged(impact.Damage), new TargetImpact(impact.Position, shielded, impact.Damage));
    }

    /// <summary>True when the hull point lies in the front shield's part of the hull, seen from the center.</summary>
    private bool Shields(Vec2 hullPoint)
    {
        return Kind.FrontShield?.Covers(Motion, hullPoint) ?? false;
    }

    /// <summary>One step of the mortar: a shell that is due flies at its spot of the salvo, worked out from how the ship flies now.</summary>
    private TargetShot Lobbed(MortarParameters mortar, ShipState ship, double deltaSeconds)
    {
        var step = Gun.Step(mortar, MayStart(ship), deltaSeconds);
        var aimed = this with { Gun = step.Gun };
        if (step.Shot is not { } shot)
        {
            return new TargetShot(aimed, null);
        }

        var spot = mortar.Target(shot, ship, Kind.AimLead);
        return new TargetShot(aimed with { Phase = Phase with { Fired = true } }, null, Toward(spot), step.OpensBurst)
        {
            Shell = new MortarShell(MuzzlePoint, spot, 0, mortar, Source(ShipAttack.Mortar)),
        };
    }

    /// <summary>One step of the launcher: a missile that is due leaves in its direction of the salvo's fan around the line to the ship.</summary>
    private TargetShot Launched(LauncherParameters launcher, ShipState ship, double deltaSeconds)
    {
        var step = Gun.Step(launcher, MayStart(ship), deltaSeconds);
        var aimed = this with { Gun = step.Gun };
        if (step.Shot is not { } shot)
        {
            return new TargetShot(aimed, null);
        }

        var direction = launcher.Direction(shot, Toward(ship.Position));
        return new TargetShot(aimed with { Phase = Phase with { Fired = true } }, null, direction, step.OpensBurst)
        {
            Missile = HostileMissile.Launched(Position, direction, launcher, Source(ShipAttack.Missile)),
        };
    }

    /// <summary>One step of the mine layer: a mine that is due stays where its hatch is now.</summary>
    private TargetShot Laid(LayerParameters layer, ShipState ship, double deltaSeconds)
    {
        var step = Gun.Step(layer, MayStart(ship), deltaSeconds);
        var aimed = this with { Gun = step.Gun };
        if (step.Shot is null)
        {
            return new TargetShot(aimed, null);
        }

        return new TargetShot(aimed with { Phase = Phase with { Fired = true } }, null, OpensBurst: step.OpensBurst)
        {
            Mine = HostileMine.Laid(MuzzlePoint, layer, Source(ShipAttack.Mine)),
        };
    }

    /// <summary>One step of the thrower: a branch that is due leaves the nose straight ahead.</summary>
    private TargetShot Thrown(ThrowerParameters thrower, ShipState ship, double deltaSeconds)
    {
        var step = Gun.Step(thrower, MayStart(ship), deltaSeconds);
        var aimed = this with { Gun = step.Gun };
        if (step.Shot is null)
        {
            return new TargetShot(aimed, null);
        }

        var forward = Vec2.FromAngle(Motion.Heading);
        return new TargetShot(aimed with { Phase = Phase with { Fired = true } }, null, forward, step.OpensBurst)
        {
            Branch = HostileBranch.Thrown(NosePoint, forward, thrower, Source(ShipAttack.Branch)),
        };
    }

    /// <summary>Unit vector to the point; along the nose when the enemy is on it.</summary>
    private Vec2 Toward(Vec2 point)
    {
        var offset = point - Position;
        return offset.Length > 0 ? offset * (1 / offset.Length) : Vec2.FromAngle(Motion.Heading);
    }

    /// <summary>One step of its cloak, for a kind with one; it neither starts nor stays on while the enemy warns of an attack.</summary>
    private Enemy CloakStepped(Surroundings around, double deltaSeconds)
    {
        if (Kind.Cloak is not { } cloak)
        {
            return this;
        }

        var warns = WindUpFraction > 0;
        var mayStart = !warns && (CurrentPhase.Part?.MayCloak(this, around) ?? true);
        var evades = !warns && cloak.Evade is { } evade && IsPressed(evade, around);
        return (this with { Cloak = Cloak.Step(cloak, mayStart, evades, deltaSeconds) }).Uncloaked();
    }

    /// <summary>True when it has reason to get away: it noticed a missile locked on it, or it lost enough hull points in plain sight.</summary>
    private bool IsPressed(EvadeParameters evade, Surroundings around)
    {
        return Cloak.HullLost >= evade.HullLost || MissileWatch.AtSelf(this, around, evade.MissileReaction) is not null;
    }

    /// <summary>The enemy with its cloak off if it warns of an attack or fires; else the same.</summary>
    private Enemy Uncloaked()
    {
        return Kind.Cloak is { } cloak && WindUpFraction > 0 ? this with { Cloak = Cloak.Off(cloak) } : this;
    }

    /// <summary>One step of self-repair, for a kind that repairs: the calm grows, and once it lasted the delay the hull comes back.</summary>
    private Enemy Repaired(double deltaSeconds)
    {
        if (Kind.Repair is not { } repair)
        {
            return this;
        }

        var calmer = Repair with { Calm = Repair.Calm + deltaSeconds };
        return this with { Hull = calmer.Repaired(Hull, FullHull, repair, deltaSeconds), Repair = calmer };
    }
}

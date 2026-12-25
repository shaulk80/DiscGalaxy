using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>An enemy kind for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestEnemies
{
    /// <summary>The fighter's run-in: within 0.2 rad of the lead point; breaks off at 100 px. As in all its phases: 40 px from mates, 20 px from obstacles, 4 s at most.</summary>
    public static readonly RunInPart RunIn = new(FireCone: 0.2, BreakDistance: 100, Spacing: 40, Clearance: 20, MaxSeconds: 4);

    /// <summary>The fighter's break-away: ends 100 px past the ship.</summary>
    public static readonly BreakAwayPart BreakAway = new(Distance: 100, Spacing: 40, Clearance: 20, MaxSeconds: 4);

    /// <summary>The fighter's regroup: 300 px behind the ship, within 50 px.</summary>
    public static readonly RegroupPart Regroup = new(Distance: 300, ArriveRadius: 50, Spacing: 40, Clearance: 20, WaitSeconds: 4);

    /// <summary>The fighter's flank: to 400 px from the ship, within 50 px.</summary>
    public static readonly FlankPart Flank = new(Distance: 400, ArriveRadius: 50, Spacing: 40, Clearance: 20, MaxSeconds: 4);

    /// <summary>
    /// The diamond hull (reach 10), 20 hull points, no drag; acceleration 100, top speed 200, turn rate 2; a gun of range
    /// 500 that winds up 0.5 s and fires 2 rounds of 5 damage 0.25 s apart at 500 px/s, then cools down 2 s; flies
    /// its passes in four phases: run-in, break-away, regroup, flank, and again.
    /// </summary>
    public static readonly EnemyKind Fighter = new(
        Id: "fighter",
        Name: "Test fighter",
        Hull: TestHulls.Diamond,
        HullPoints: 20,
        Flight: new FlightParameters(
            Acceleration: 100,
            BrakeDeceleration: 50,
            StrafeAcceleration: 40,
            MaxSpeed: 200,
            TurnRate: 2,
            AssistDrag: 0,
            AssistMode: FlightAssistMode.Drag,
            AssistGrip: 0,
            AssistSteerRate: 0),
        Gun: new GunParameters(Range: 500, WindUp: 0.5, Cooldown: 2, Damage: 5, RoundSpeed: 500, Shots: 2, ShotInterval: 0.25),
        Phases:
        [
            new EnemyPhase("run-in", RunIn: RunIn, OnSuccess: "break-away", OnMiss: "break-away"),
            new EnemyPhase("break-away", BreakAway: BreakAway, OnSuccess: "regroup", OnMiss: "regroup"),
            new EnemyPhase("regroup", Regroup: Regroup, OnSuccess: "flank", OnMiss: "flank"),
            new EnemyPhase("flank", Flank: Flank, OnSuccess: "run-in", OnMiss: "run-in"),
        ]);

    /// <summary>The fighter with side grip, quicker engines and turns, so it can steer around things in a short test.</summary>
    public static readonly EnemyKind Agile = Fighter with
    {
        Flight = Fighter.Flight with { Acceleration = 400, MaxSpeed = 300, TurnRate = 4, AssistMode = FlightAssistMode.SideGrip, AssistGrip = 4 },
    };

    /// <summary>The gunship's only phase, a stand-off: within 0.1 rad of the lead point; closes in to 300 px; 20 px from asteroids.</summary>
    public static readonly StandoffPart Standoff = new(FireCone: 0.1, KeepDistance: 300, Clearance: 20);

    /// <summary>
    /// A box 80 px long and 40 px wide (corners at x = +-40, y = +-20), 100 hull points, mass 4 (the ship takes 4/5 of a
    /// bump); a front shield of radius 50 that covers 1 rad to each side of the nose (the box's front corners lie
    /// 0.46 rad off it); brakes at 100 px/s/s, turns 0.5 rad/s; the fighter's gun; flies the <see cref="Standoff"/>.
    /// </summary>
    public static readonly EnemyKind Gunship = new(
        Id: "gunship",
        Name: "Test gunship",
        Hull: [new(40, -20), new(40, 20), new(-40, 20), new(-40, -20)],
        HullPoints: 100,
        Flight: new FlightParameters(
            Acceleration: 100,
            BrakeDeceleration: 100,
            StrafeAcceleration: 40,
            MaxSpeed: 200,
            TurnRate: 0.5,
            AssistDrag: 0,
            AssistMode: FlightAssistMode.Drag,
            AssistGrip: 0,
            AssistSteerRate: 0),
        Gun: new GunParameters(Range: 500, WindUp: 0.5, Cooldown: 2, Damage: 5, RoundSpeed: 500),
        Phases: [new EnemyPhase("stand-off", Standoff)],
        FrontShield: new FrontShieldParameters(HalfAngle: 1),
        Mass: 4);

    /// <summary>The gunship at the origin, nose east (+X), moving at the velocity.</summary>
    public static Enemy GunshipAtOrigin(Vec2 velocity = default)
    {
        return new Enemy(Gunship, new ShipState(Vec2.Zero, velocity, 0), Gunship.HullPoints);
    }

    /// <summary>The fighter at the position, with its nose along the heading, in the phase (the start of the run-in by default).</summary>
    public static Enemy At(Vec2 position, double heading, Vec2 velocity = default, PhaseState phase = default)
    {
        return new Enemy(Fighter, new ShipState(position, velocity, heading), Fighter.HullPoints, Phase: phase);
    }

    /// <summary>The state of a <see cref="Fighter"/> in the named one of its phases.</summary>
    public static PhaseState InPhase(string name, double seconds = 0, double bearing = 0, bool fired = false)
    {
        return new PhaseState(IndexOf(Fighter, name), seconds, bearing, fired);
    }

    /// <summary>The state of a <see cref="Raider"/> in the named one of its phases.</summary>
    public static PhaseState InRaidPhase(string name, double seconds = 0, double losingSeconds = 0)
    {
        return new PhaseState(IndexOf(Raider, name), seconds, LosingSeconds: losingSeconds);
    }

    private static int IndexOf(EnemyKind kind, string phaseName)
    {
        return kind.Phases.ToList().FindIndex(phase => phase.Name == phaseName);
    }

    /// <summary>What the only target of a fight sees: the ship, itself, the arena, the fight's start.</summary>
    public static Surroundings Alone(Enemy enemy, ShipState ship, ArenaLayout arena)
    {
        return new Surroundings(ship, [enemy], 0, arena, 0);
    }

    /// <summary>The raider's hold: 300 px off for 1 s, then until the ship is within 400 px. As in all its phases: 20 px from obstacles.</summary>
    public static readonly HoldPart Hold = new(Distance: 300, WaitSeconds: 1, ShipRange: 400, Clearance: 20);

    /// <summary>The raider's rush: 4 s at most, 0.3 s of losing ground; strikes for 10 damage once the ship's hull is within 30 px of its center.</summary>
    public static readonly RushPart Rush = new(MaxSeconds: 4, LoseSeconds: 0.3, StrikeRadius: 30, StrikeDamage: 10, Clearance: 20);

    /// <summary>
    /// The diamond hull (reach 10), 40 hull points, no drag; acceleration and braking 400, top speed 300 (the test ship's
    /// 200, its afterburner's 400), turn rate 3; no gun; raids in five phases: hold, signal (0.5 s), rush, and after a
    /// strike retreat (2 s at most), after a miss regroup (a hold of 0.4 s); repairs 5 points a second after 2 s without
    /// a hit, half of each hit's damage at most.
    /// </summary>
    public static readonly EnemyKind Raider = new(
        Id: "raider",
        Name: "Test raider",
        Hull: TestHulls.Diamond,
        HullPoints: 40,
        Flight: new FlightParameters(
            Acceleration: 400,
            BrakeDeceleration: 400,
            StrafeAcceleration: 100,
            MaxSpeed: 300,
            TurnRate: 3,
            AssistDrag: 0,
            AssistMode: FlightAssistMode.Drag,
            AssistGrip: 0,
            AssistSteerRate: 0),
        Phases:
        [
            new EnemyPhase("hold", Hold: Hold, OnSuccess: "signal"),
            new EnemyPhase("signal", Signal: new SignalPart(Seconds: 0.5, AimLine: 400), OnSuccess: "rush"),
            new EnemyPhase("rush", Rush: Rush, OnSuccess: "retreat", OnMiss: "regroup"),
            new EnemyPhase("retreat", Retreat: new RetreatPart(Distance: 300, Clearance: 20, MaxSeconds: 2), OnSuccess: "hold", OnMiss: "hold"),
            new EnemyPhase("regroup", Hold: Hold with { WaitSeconds = 0.4 }, OnSuccess: "signal"),
        ],
        Repair: new RepairParameters(Delay: 2, PerSecond: 5, Share: 0.5));

    /// <summary>The raider at the position, nose along the heading, in the phase (the start of the hold by default).</summary>
    public static Enemy RaiderAt(Vec2 position, double heading, Vec2 velocity = default, PhaseState phase = default)
    {
        return new Enemy(Raider, new ShipState(position, velocity, heading), Raider.HullPoints, Phase: phase);
    }

    /// <summary>
    /// The mortar's salvo: range 500 px, a wind-up of 0.5 s, then four shells 0.25 s apart that fly 1 s each and
    /// burst for 10 damage within 40 px: where the ship is, then where it will be if it flies 30 degrees to the left, 30
    /// degrees to the right (both at least 60 px beside its path) and straight on; a cooldown of 2 s.
    /// </summary>
    public static readonly MortarParameters Salvo = new(
        Range: 500,
        WindUp: 0.5,
        Cooldown: 2,
        ShotInterval: 0.25,
        FlightSeconds: 1,
        Damage: 10,
        BlastRadius: 40,
        Spots: [new(0), new(1, -Math.PI / 6, 60), new(1, Math.PI / 6, 60), new(1)]);

    /// <summary>The gunship's hull and engines with neither its gun nor its shield: it shells the ship with the <see cref="Salvo"/> from 300 px off.</summary>
    public static readonly EnemyKind Mortar = Gunship with
    {
        Id = "mortar",
        Name = "Test mortar",
        Gun = null,
        FrontShield = null,
        Mortar = Salvo,
        Phases = [new EnemyPhase("bombard", Bombard: new BombardPart(Distance: 300, Clearance: 20))],
    };

    /// <summary>The mortar at the origin at rest, nose along the heading.</summary>
    public static Enemy MortarAtOrigin(double heading = 0, GunState gun = default)
    {
        return new Enemy(Mortar, new ShipState(Vec2.Zero, Vec2.Zero, heading), Mortar.HullPoints, gun);
    }

    /// <summary>
    /// The boat's salvo: range 500 px, a wind-up of 0.5 s, then two missiles 0.25 s apart, half a radian to each side of
    /// the line to the ship, that fly 100 px/s, turn 1 rad/s and last 3 s, and burst for 10 damage within 40 px; 5 hull
    /// points within 8 px shoot one down; a cooldown of 2 s.
    /// </summary>
    public static readonly LauncherParameters Rockets = new(
        Range: 500,
        WindUp: 0.5,
        Cooldown: 2,
        Damage: 10,
        BlastRadius: 40,
        Speed: 100,
        TurnRate: 1,
        FlightSeconds: 3,
        MissileHull: 5,
        MissileRadius: 8,
        Shots: 2,
        ShotInterval: 0.25,
        Spread: 1);

    /// <summary>The agile fighter's hull and engines with a launcher in place of its gun: it circles the ship 300 px off, half a radian ahead of itself, and leaves 0.4 s after a mate's salvo.</summary>
    public static readonly EnemyKind Boat = Agile with
    {
        Id = "boat",
        Name = "Test boat",
        Gun = null,
        Launcher = Rockets,
        Phases = [new EnemyPhase("skirmish", Skirmish: new SkirmishPart(Distance: 300, Lead: 0.5, Clearance: 20, TurnSeconds: 0.4))],
    };

    /// <summary>The boat at the position, nose along the heading.</summary>
    public static Enemy BoatAt(Vec2 position, double heading = 0, Vec2 velocity = default, GunState gun = default)
    {
        return new Enemy(Boat, new ShipState(position, velocity, heading), Boat.HullPoints, gun);
    }

    /// <summary>A missile of the <see cref="Rockets"/> at the position, launched by target 0.</summary>
    public static HostileMissile MissileAt(Vec2 position, double heading, double secondsLeft = 3)
    {
        return new HostileMissile(position, heading, secondsLeft, Rockets.MissileHull, Rockets, new DamageSource(RosterShip.Enemy, Boat, ShipAttack.Missile), 0);
    }

    /// <summary>
    /// The layer's mines: range 500 px, a wind-up of 0.5 s, then two mines 0.25 s apart, armed after 1 s, gone after 3 s,
    /// that creep 20 px/s, are set off within 30 px and burst for 10 damage within 40 px; 5 hull points within 8 px shoot
    /// one; at most 4 out; a cooldown of 2 s.
    /// </summary>
    public static readonly LayerParameters Mines = new(
        Range: 500,
        WindUp: 0.5,
        Cooldown: 2,
        Damage: 10,
        BlastRadius: 40,
        TriggerRadius: 30,
        ArmSeconds: 1,
        LifeSeconds: 3,
        CreepSpeed: 20,
        MineHull: 5,
        MineRadius: 8,
        Cap: 4,
        Shots: 2,
        ShotInterval: 0.25);

    /// <summary>The agile fighter's hull and engines with a mine layer in place of its gun: it circles the ship 300 px off, half a radian ahead of itself.</summary>
    public static readonly EnemyKind Minelayer = Agile with
    {
        Id = "minelayer",
        Name = "Test minelayer",
        Gun = null,
        Layer = Mines,
        Phases = [new EnemyPhase("lay", Lay: new LayPart(Distance: 300, Lead: 0.5, Clearance: 20))],
    };

    /// <summary>The minelayer at the position, nose along the heading.</summary>
    public static Enemy MinelayerAt(Vec2 position, double heading = 0, Vec2 velocity = default, GunState gun = default)
    {
        return new Enemy(Minelayer, new ShipState(position, velocity, heading), Minelayer.HullPoints, gun);
    }

    /// <summary>A mine of the <see cref="Mines"/> at the position, armed unless its age says otherwise, laid by target 0.</summary>
    public static HostileMine MineAt(Vec2 position, double age = 1.5)
    {
        return HostileMine.Laid(position, Mines, new DamageSource(RosterShip.Enemy, Minelayer, ShipAttack.Mine)) with { Age = age, Shooter = 0 };
    }

    /// <summary>
    /// The verger's branch: range 300 px, a wind-up of 0.5 s of which it holds steady for the last 0.2 s, 10 damage a hit,
    /// 20 px to its rim; it flies out 400 px in 1 s (so it leaves at 800 px/s and loses 800 px/s each second), hangs 0.2 s
    /// and flies back; a cooldown of 1 s.
    /// </summary>
    public static readonly ThrowerParameters Branch = new(
        Range: 300,
        WindUp: 0.5,
        Steady: 0.2,
        Cooldown: 1,
        Damage: 10,
        Radius: 20,
        Reach: 400,
        OutSeconds: 1,
        HangSeconds: 0.2);

    /// <summary>The agile fighter's hull and engines with a thrower in place of its gun: it slides round the ship 200 px off at 30 px/s, and turns away within 80 px.</summary>
    public static readonly EnemyKind Verger = Agile with
    {
        Id = "verger",
        Name = "Test verger",
        Gun = null,
        Thrower = Branch,
        Phases = [new EnemyPhase("throw", Throw: new ThrowPart(Distance: 200, NearDistance: 80, Lead: 0.5, SlideSpeed: 30, FireCone: 0.2, Clearance: 20))],
    };

    /// <summary>The verger at the position, nose along the heading.</summary>
    public static Enemy VergerAt(Vec2 position, double heading = 0, Vec2 velocity = default, GunState gun = default)
    {
        return new Enemy(Verger, new ShipState(position, velocity, heading), Verger.HullPoints, gun);
    }

    /// <summary>A branch of the <see cref="Branch"/> at the position on its leg, thrown along the direction by target 0.</summary>
    public static HostileBranch BranchAt(Vec2 position, Vec2 direction, BranchLeg leg = BranchLeg.Out, double legSeconds = 0)
    {
        return HostileBranch.Thrown(position, direction, Branch, new DamageSource(RosterShip.Enemy, Verger, ShipAttack.Branch)) with { Leg = leg, LegSeconds = legSeconds, Shooter = 0 };
    }

    /// <summary>The verger with a branch that guards it: it sends rounds back up to 0.4 rad off the way they came, for 2 s.</summary>
    public static readonly EnemyKind Guard = Verger with
    {
        Id = "guard",
        Name = "Test guard",
        Thrower = Branch with { Mirror = new MirrorParameters(RimAngle: 0.4, RoundSeconds: 2) },
    };

    /// <summary>The guard at the position at rest, nose along the heading, just after a throw, so it does not throw again for a while.</summary>
    public static Enemy GuardAt(Vec2 position, double heading)
    {
        return new Enemy(Guard, new ShipState(position, Vec2.Zero, heading), Guard.HullPoints, new GunState(0, Branch.Cooldown));
    }

    /// <summary>The guard's branch at the position on its leg, thrown along the direction by target 0.</summary>
    public static HostileBranch GuardBranchAt(Vec2 position, Vec2 direction, BranchLeg leg = BranchLeg.Out)
    {
        return HostileBranch.Thrown(position, direction, Guard.Thrower!, new DamageSource(RosterShip.Enemy, Guard, ShipAttack.Branch)) with { Leg = leg, Shooter = 0 };
    }

    /// <summary>A cloak of 2 s that settles in 0.5 s, lets its enemy fly 400 px/s and recovers in 3 s.</summary>
    public static readonly CloakParameters Cloak = new(Seconds: 2, Recover: 3, Settle: 0.5, Speed: 400, Sound: "cloak-on", OffSound: "cloak-off");

    /// <summary>
    /// The agile fighter with its gun and a cloak: it circles the ship 300 px off, cloaks within 400 px, and after 1 s in the
    /// cloak strikes from within 150 px; it holds steady for the last 0.2 s of its wind-up of 0.5 s.
    /// </summary>
    public static readonly EnemyKind Stalker = Agile with
    {
        Id = "stalker",
        Name = "Test stalker",
        Cloak = Cloak,
        Phases = [new EnemyPhase("ambush", Ambush: new AmbushPart(Distance: 300, CloakRange: 400, StalkSeconds: 1, StrikeDistance: 150, Lead: 0.5, FireCone: 0.2, Steady: 0.2, Clearance: 20))],
    };

    /// <summary>The stalker that also gets away in its cloak: from a missile 0.5 s after its launch, or once it lost 8 hull points in plain sight; again after 6 s.</summary>
    public static readonly EnemyKind Evader = Stalker with
    {
        Id = "evader",
        Name = "Test evader",
        Cloak = Cloak with { Evade = new EvadeParameters(MissileReaction: 0.5, HullLost: 8, Cooldown: 6) },
    };

    /// <summary>The stalker at the position, nose along the heading.</summary>
    /// <param name="cloak">Left out, ready.</param>
    public static Enemy StalkerAt(Vec2 position, double heading = 0, CloakState cloak = default, GunState gun = default)
    {
        return new Enemy(Stalker, new ShipState(position, Vec2.Zero, heading), Stalker.HullPoints, gun, Cloak: cloak);
    }

    /// <summary>
    /// The agile fighter that teleports: it recharges 1 s circling the ship 300 px off, marks a spot as far from it for 0.5 s
    /// and lands there, unless the ship is within 50 px of it.
    /// </summary>
    public static readonly TeleportPart Teleport = new(Distance: 300, Recharge: 1, MarkSeconds: 0.5, ShipRoom: 50, Lead: 0.5, Clearance: 20, Sound: "mark", JumpSound: "jump");

    /// <summary>
    /// The agile fighter with one round to a burst and no more than its wind-up of 0.5 s to warn: it teleports, then fires
    /// once from there, steady for the last 0.2 s, or gives up after 2 s.
    /// </summary>
    public static readonly EnemyKind Marksman = Agile with
    {
        Id = "marksman",
        Name = "Test marksman",
        Gun = new GunParameters(Range: 500, WindUp: 0.5, Cooldown: 0.5, Damage: 5, RoundSpeed: 500),
        Phases =
        [
            new EnemyPhase("teleport", Teleport: Teleport, OnSuccess: "snipe"),
            new EnemyPhase("snipe", Snipe: new SnipePart(FireCone: 0.1, Steady: 0.2, MaxSeconds: 2), OnSuccess: "teleport", OnMiss: "teleport"),
        ],
    };

    /// <summary>The marksman at the position at rest, nose along the heading.</summary>
    /// <param name="phase">Left out, the start of its recharge.</param>
    public static Enemy MarksmanAt(Vec2 position, double heading = 0, PhaseState phase = default, GunState gun = default)
    {
        return new Enemy(Marksman, new ShipState(position, Vec2.Zero, heading), Marksman.HullPoints, gun, Phase: phase);
    }

    /// <summary>The mender's link: to its own kind and the raider, within 200 px, after 1 s without a hit; 10 hull points a second for 5 s at most, from 60 px beside the patient.</summary>
    public static readonly MendPart Mend = new(Kinds: ["mender", "raider"], Range: 200, Distance: 60, Delay: 1, PerSecond: 10, Clearance: 5, MaxSeconds: 5);

    /// <summary>
    /// The agile fighter with 40 hull points that does not repair itself; a mender can restore half of its damage. It runs in, mends, and breaks
    /// away when there is nothing to mend or its link is cut.
    /// </summary>
    public static readonly EnemyKind Mender = Agile with
    {
        Id = "mender",
        Name = "Test mender",
        HullPoints = 40,
        Repair = new RepairParameters(Delay: 0, PerSecond: 0, Share: 0.5),
        Phases =
        [
            new EnemyPhase("run-in", RunIn: RunIn, OnSuccess: "mend", OnMiss: "mend"),
            new EnemyPhase("mend", Mend: Mend, OnSuccess: "run-in", OnMiss: "break-away"),
            new EnemyPhase("break-away", BreakAway: BreakAway, OnSuccess: "run-in", OnMiss: "run-in"),
        ],
    };

    /// <summary>The mender at the position at rest, in the phase, after the damage (half of it can be restored) and so many seconds without a hit.</summary>
    /// <param name="patient">Whom it mends already; null for no one yet.</param>
    public static Enemy MenderAt(Vec2 position, string phase = "mend", double damage = 0, double calm = 9, int? patient = null, bool linked = false)
    {
        var state = new PhaseState(IndexOf(Mender, phase), 0.5, Patient: patient, Linked: linked);
        return new Enemy(Mender, new ShipState(position, Vec2.Zero, 0), Mender.HullPoints - damage, Repair: new RepairState(calm, damage / 2), Phase: state);
    }

    public static readonly EnemyCatalog Catalog = new([Fighter]);
}

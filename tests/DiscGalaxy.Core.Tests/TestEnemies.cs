using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>An enemy kind for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestEnemies
{
    /// <summary>
    /// The fighter's passes: within 0.2 rad of the lead point; passes start 400 px out and break off at 100 px; the
    /// swarm gathers 300 px behind the ship, within 50 px; keeps 40 px from other enemies and 20 px from obstacles;
    /// phases last at most 4 s.
    /// </summary>
    public static readonly PassBehavior Passes = new(
        FireCone: 0.2,
        PassDistance: 400,
        BreakDistance: 100,
        RegroupDistance: 300,
        ArriveRadius: 50,
        Spacing: 40,
        Clearance: 20,
        PhaseSeconds: 4);

    /// <summary>
    /// The diamond hull (reach 10), 20 hull points, no drag; acceleration 100, top speed 200, turn rate 2; a gun of range
    /// 500 that winds up 0.5 s and fires 2 rounds of 5 damage 0.25 s apart at 500 px/s, then cools down 2 s; flies
    /// the <see cref="Passes"/>.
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
        Passes: Passes);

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

    /// <summary>The fighter at the position, with its nose along the heading, in the pass phase (a run-in by default).</summary>
    public static Enemy At(Vec2 position, double heading, Vec2 velocity = default, PassState pass = default)
    {
        return new Enemy(Fighter, new ShipState(position, velocity, heading), Fighter.HullPoints, default, pass);
    }

    /// <summary>What the only target of a fight sees: the ship, itself, the arena, the fight's start.</summary>
    public static Surroundings Alone(Enemy enemy, ShipState ship, ArenaLayout arena)
    {
        return new Surroundings(ship, [enemy], 0, arena, 0);
    }

    /// <summary>
    /// The raid: holds 300 px off for 1 s, signals 0.5 s when the ship is within 400 px, rushes or retreats at most
    /// 2 s, strikes for 10 damage once the ship's hull is within 30 px of its center, keeps 20 px from obstacles.
    /// </summary>
    public static readonly RaidBehavior Raid = new(
        HoldDistance: 300,
        HoldSeconds: 1,
        RushRange: 400,
        SignalSeconds: 0.5,
        RunSeconds: 2,
        RushSeconds: 4,
        LoseSeconds: 0.3,
        RegroupSeconds: 0.4,
        StrikeRadius: 30,
        StrikeDamage: 10,
        Clearance: 20);

    /// <summary>
    /// The diamond hull (reach 10), 40 hull points, no drag; acceleration and braking 400, top speed 300 (the test ship's
    /// 200, its afterburner's 400), turn rate 3; no gun; flies the <see cref="Raid"/>; repairs 5 points a second after
    /// 2 s without a hit, half of each hit's damage at most.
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
        Raid: Raid,
        Repair: new RepairParameters(Delay: 2, PerSecond: 5, Share: 0.5));

    /// <summary>The raider at the position, nose along the heading, in the raid state (the start of a hold by default).</summary>
    public static Enemy RaiderAt(Vec2 position, double heading, Vec2 velocity = default, RaidState raid = default)
    {
        return new Enemy(Raider, new ShipState(position, velocity, heading), Raider.HullPoints, Raid: raid);
    }

    public static readonly EnemyCatalog Catalog = new([Fighter]);
}

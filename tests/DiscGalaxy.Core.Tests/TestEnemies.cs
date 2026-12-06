using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>An enemy kind for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestEnemies
{
    /// <summary>
    /// The diamond hull (reach 10), 20 hull points, no drag; acceleration 100, top speed 200, turn rate 2; a gun of range
    /// 500 that winds up 0.5 s and fires 2 rounds of 5 damage 0.25 s apart at 500 px/s, then cools down 2 s;
    /// fires within 0.2 rad of the lead point; passes start 400 px out and break off at 100 px; the swarm gathers
    /// 300 px behind the ship, within 50 px; keeps 40 px from other enemies and 20 px from obstacles; phases last
    /// at most 4 s.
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
        Behavior: new EnemyBehavior(
            FireCone: 0.2,
            PassDistance: 400,
            BreakDistance: 100,
            RegroupDistance: 300,
            ArriveRadius: 50,
            Spacing: 40,
            Clearance: 20,
            PhaseSeconds: 4));

    /// <summary>The fighter with side grip, quicker engines and turns, so it can steer around things in a short test.</summary>
    public static readonly EnemyKind Agile = Fighter with
    {
        Flight = Fighter.Flight with { Acceleration = 400, MaxSpeed = 300, TurnRate = 4, AssistMode = FlightAssistMode.SideGrip, AssistGrip = 4 },
    };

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

    public static readonly EnemyCatalog Catalog = new([Fighter]);
}

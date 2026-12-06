using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>An enemy kind for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestEnemies
{
    /// <summary>
    /// The diamond hull (reach 10), 20 hull points, no drag; acceleration 100, top speed 200, turn rate 2; a gun of range
    /// 500 that winds up 0.5 s and fires 2 rounds of 5 damage 0.25 s apart at 500 px/s, then cools down 2 s;
    /// keeps 100 px from the ship and fires within 0.2 rad of the lead point.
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
        Behavior: new EnemyBehavior(KeepDistance: 100, FireCone: 0.2));

    /// <summary>The fighter at the position, at rest, with its nose along the heading.</summary>
    public static Enemy At(Vec2 position, double heading, Vec2 velocity = default)
    {
        return new Enemy(Fighter, new ShipState(position, velocity, heading), Fighter.HullPoints);
    }

    public static readonly EnemyCatalog Catalog = new([Fighter]);
}

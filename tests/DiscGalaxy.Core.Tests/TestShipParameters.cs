using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Round tuning values for the Core tests, so expected results can be worked out by hand.</summary>
public static class TestShipParameters
{
    public static readonly ShipParameters Default = new(
        Id: "test",
        Name: "Test",
        Acceleration: 100,
        BrakeDeceleration: 50,
        StrafeAcceleration: 40,
        MaxSpeed: 200,
        TurnRate: 2,
        AssistDrag: 0.5,
        AssistMode: FlightAssistMode.Drag,
        AssistGrip: 3,
        AssistSteerRate: 2,
        Energy: new EnergyParameters(Capacity: 100, RechargePerSecond: 10, CombinedFireFactor: 1.5),
        Afterburner: new AfterburnerParameters(Acceleration: 300, MaxSpeed: 400, EnergyPerSecond: 30, Slowdown: 100),
        Hull: TestHulls.Diamond,
        Slots: [new(MountKind.Turret, new(0, -4), "cannon"), new(MountKind.Turret, new(0, 4), "cannon")],
        HullPoints: 100,
        Shield: new ShieldParameters(EnergyPerSecond: 20, EnergyPerDamage: 2, Radius: 15, MaxSeconds: 3, Cooldown: 2),
        Dash: new DashParameters(EnergyPerDash: 25, Speed: 300, Seconds: 0.2, Cooldown: 1, DoubleTapSeconds: 0.3),
        Mounts: new ShipMounts(Engine: new(-5, 0), Thrusters: [new(2, -3), new(2, 3)]));

    /// <summary>The same ship without aether drag, so speeds add up exactly.</summary>
    public static readonly ShipParameters NoDrag = Default with { AssistDrag = 0 };
}

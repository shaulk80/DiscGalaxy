using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Weapons for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestWeapons
{
    /// <summary>The test weapons go on turrets only.</summary>
    private static readonly IReadOnlyList<MountKind> Turret = [MountKind.Turret];

    /// <summary>Two shots a second, 10 energy each, 5 damage; rounds fly 1000 px/s for half a second.</summary>
    public static readonly WeaponParameters Cannon = new(
        "cannon",
        "Cannon",
        WeaponKind.Cannon,
        Turret,
        new CannonParameters(Reload: 0.5, EnergyPerShot: 10, Damage: 5, RoundSpeed: 1000, Range: 500));

    /// <summary>The cannon's shot as three pellets of 5 damage in a fan of 0.4 rad.</summary>
    public static readonly WeaponParameters Scatter = new(
        "scatter",
        "Scatter",
        WeaponKind.Cannon,
        Turret,
        new CannonParameters(Reload: 0.5, EnergyPerShot: 10, Damage: 5, RoundSpeed: 1000, Range: 500, Pellets: 3, Spread: 0.4));

    /// <summary>Reaches 500 px, 10 damage and 20 energy a second.</summary>
    public static readonly WeaponParameters Beam = new(
        "beam",
        "Beam",
        WeaponKind.Beam,
        Turret,
        Beam: new BeamParameters(Range: 500, DamagePerSecond: 10, EnergyPerSecond: 20));

    /// <summary>The beam as a strip 40 px wide, with a loop of its own.</summary>
    public static readonly WeaponParameters WideBeam = Beam with
    {
        Id = "wide",
        Beam = Beam.Beam! with { Width = 40 },
        Sound = "wide",
    };

    /// <summary>Reaches 500 px; a pulse of 6 damage a second, 10 energy each, with a sound of its own.</summary>
    public static readonly WeaponParameters PulseBeam = new(
        "pulse",
        "Pulse beam",
        WeaponKind.Beam,
        Turret,
        Beam: new BeamParameters(Range: 500, Pulse: new PulseParameters(Reload: 1, Damage: 6, EnergyPerShot: 10)),
        Sound: "pulse");

    /// <summary>
    /// One launch a second, 10 energy, 8 damage in a blast of radius 50; flies 500 px/s for one second, turns 2 rad/s,
    /// locks a drone up to 100 px from the mouse.
    /// </summary>
    public static readonly WeaponParameters Missile = new(
        "missile",
        "Missile",
        WeaponKind.Missile,
        Turret,
        Missile: new MissileParameters(Reload: 1, EnergyPerShot: 10, Damage: 8, BlastRadius: 50, Speed: 500, TurnRate: 2, Range: 500, LockRadius: 100));

    /// <summary>The missile as a swarm of three in a fan of 0.6 rad, locking drones up to 200 px from the mouse, with a sound of its own.</summary>
    public static readonly WeaponParameters Swarm = Missile with
    {
        Id = "swarm",
        Missile = Missile.Missile! with { LockRadius = 200, Count = 3, Spread = 0.6 },
        Sound = "swarm",
    };

    /// <summary>
    /// A mine every half second, 10 energy, 8 damage in a blast of radius 50; arms after 0.5 s, set off by a drone within
    /// 30 px, blows on its own after 2 s; at most 2 out per slot.
    /// </summary>
    public static readonly WeaponParameters MineLayer = new(
        "mines",
        "Mine layer",
        WeaponKind.Mine,
        Turret,
        Mine: new MineParameters(Reload: 0.5, EnergyPerShot: 10, Damage: 8, BlastRadius: 50, ArmSeconds: 0.5, TriggerRadius: 30, LifeSeconds: 2, Cap: 2));

    /// <summary>
    /// A shell a second, 10 energy, 8 damage in a blast of radius 50; flies 500 px/s for one second, a press detonates it
    /// from 0.2 s on.
    /// </summary>
    public static readonly WeaponParameters ShellGun = new(
        "shells",
        "Shell gun",
        WeaponKind.Shell,
        Turret,
        Shell: new ShellParameters(Reload: 1, EnergyPerShot: 10, Damage: 8, BlastRadius: 50, Speed: 500, Range: 500, ArmSeconds: 0.2));

    public static IReadOnlyList<WeaponSlot> Slots(params double[] reloadsLeft)
    {
        return [.. reloadsLeft.Select(left => new WeaponSlot(Cannon, left))];
    }
}

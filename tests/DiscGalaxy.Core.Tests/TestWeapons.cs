using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>Weapons for the Core tests, with round values so expected results can be worked out by hand.</summary>
public static class TestWeapons
{
    /// <summary>Two shots a second, 10 energy each, 5 damage; rounds fly 1000 px/s for half a second.</summary>
    public static readonly WeaponParameters Cannon = new(
        "cannon",
        "Cannon",
        WeaponKind.Cannon,
        new CannonParameters(Reload: 0.5, EnergyPerShot: 10, Damage: 5, RoundSpeed: 1000, Range: 500));

    /// <summary>Reaches 500 px, 10 damage and 20 energy a second.</summary>
    public static readonly WeaponParameters Beam = new(
        "beam",
        "Beam",
        WeaponKind.Beam,
        Beam: new BeamParameters(Range: 500, DamagePerSecond: 10, EnergyPerSecond: 20));

    public static IReadOnlyList<WeaponSlot> Slots(params double[] reloadsLeft)
    {
        return [.. reloadsLeft.Select(left => new WeaponSlot(Cannon, left))];
    }
}

using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// A shell of <see cref="TestWeapons.ShellGun"/> (500 px/s for 1 s, 8 damage in a blast of radius 50, armed after
/// 0.2 s) at the origin flying east, in a step of 0.1 s (a path of 50 px), in an arena with a wall at 1000 px and an
/// asteroid of radius 50 at (300, 0) (<see cref="TestArenas.OneAsteroid"/>); drones have radius 10.
/// </summary>
public class ShellFlightTests
{
    private const double Step = 0.1;

    private static Shell EastAged(double age, double x = 0)
    {
        return new Shell(new Vec2(x, 0), new Vec2(500, 0), age, 0, TestWeapons.ShellGun.Shell!);
    }

    private static ShellsResolved Fly(Shell shell, IReadOnlyList<int> detonated, params ITarget[] drones)
    {
        return ShellFlight.Step([shell], drones, TestArenas.OneAsteroid, detonated, Step);
    }

    private static Drone DroneAt(double x, double y)
    {
        return Drone.Start(new DronePlacement(x, y, 10, 20));
    }

    [Theory]
    [InlineData(0.5, null)]
    [InlineData(0.5, 1)]
    [InlineData(0.1, 0)]
    public void A_shell_flies_on_without_a_detonation_of_its_slot_or_before_it_is_armed(double age, int? detonatedSlot)
    {
        var resolved = Fly(EastAged(age), detonatedSlot is { } slot ? [slot] : [], DroneAt(0, 30));

        var shell = Assert.Single(resolved.Shells);
        Assert.Equal(new Vec2(50, 0), shell.Position);
        Assert.Equal(age + Step, shell.Age, 9);
        Assert.Empty(resolved.Blasts);
        Assert.Equal(20, resolved.Targets[0].Hull);
    }

    [Fact]
    public void A_detonated_shell_explodes_where_it_was_and_hits_every_drone_in_its_radius()
    {
        var resolved = Fly(EastAged(0.5), [0], DroneAt(0, 55), DroneAt(-40, 0), DroneAt(0, 65));

        Assert.Empty(resolved.Shells);
        Assert.Equal(new Blast(Vec2.Zero, 50), Assert.Single(resolved.Blasts));
        Assert.Equal([12.0, 12.0, 20.0], resolved.Targets.Select(drone => drone.Hull));
        Assert.Equal([WeaponKind.Shell, WeaponKind.Shell], resolved.Hits.Select(hit => hit.Weapon));
    }

    /// <summary>It touches a drone's hull at 40 px even unarmed, the asteroid's edge at 250 px, or its second of flight ends after 25 px.</summary>
    [Theory]
    [InlineData(0, 0, 50, 40)]
    [InlineData(0.5, 220, 900, 250)]
    [InlineData(0.95, 0, 900, 25)]
    public void A_shell_nobody_detonates_explodes_on_what_it_touches_or_when_its_flight_ends(double age, double x, double droneX, double expectedX)
    {
        var resolved = Fly(EastAged(age, x), [], DroneAt(droneX, 0));

        Assert.Empty(resolved.Shells);
        Assert.Equal(expectedX, Assert.Single(resolved.Blasts).Center.X, 6);
    }

    /// <summary>
    /// The siege cannon against the gunship of the game data at the origin, nose east at the ship: a shell flying past
    /// its nose, 75 px off its axis and clear of its hull, meets only the shield when it explodes ahead of the shield's
    /// end, and the hull from there to well behind the stern (the reason for the weapon, decision 0040).
    /// </summary>
    [Theory]
    [InlineData(120, false)]
    [InlineData(40, false)]
    [InlineData(20, true)]
    [InlineData(-80, true)]
    [InlineData(-190, true)]
    public void The_siege_cannon_reaches_behind_the_shield_of_a_gunship_that_faces_the_ship(double x, bool expectedHurt)
    {
        var cannon = GameDataFiles.Weapons().Weapons.Single(weapon => weapon.Id == "siege-cannon").Shell!;
        var kind = GameDataFiles.Enemy("brakk-gunship");
        var gunship = new Enemy(kind, new ShipState(Vec2.Zero, Vec2.Zero, 0), kind.HullPoints);
        var shell = new Shell(new Vec2(x, 75), new Vec2(-cannon.Speed, 0), 1, 0, cannon);

        var resolved = ShellFlight.Step([shell], [gunship], TestArenas.Open, [0], Step);

        Assert.Equal(kind.HullPoints - (expectedHurt ? cannon.Damage : 0), resolved.Targets[0].Hull);
        Assert.Equal(expectedHurt ? HitTarget.Target : HitTarget.Shield, Assert.Single(resolved.Hits).Target);
    }
}

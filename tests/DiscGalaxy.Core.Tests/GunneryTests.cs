using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A ship at the origin flying east at 100 px/s with a full bar, firing <see cref="TestWeapons.Cannon"/>.</summary>
public class GunneryTests
{
    private const double Step = 0.1;

    private static readonly Ship Moving = Ship.Start(TestShipParameters.Default) with
    {
        Motion = new ShipState(Vec2.Zero, new Vec2(100, 0), 0),
    };

    [Fact]
    public void A_shot_flies_toward_the_aim_plus_the_ships_velocity_and_costs_energy_and_a_reload()
    {
        var volley = Gunnery.Fire(Moving, TestWeapons.Slots(0, 0), new WeaponInput(true, new Vec2(0, 300)), Step);

        var round = Assert.Single(volley.Rounds);
        Assert.Equal(new Round(Vec2.Zero, new Vec2(100, 1000), 0.5, 5), round);
        Assert.Equal(90, volley.Ship.Energy.Amount);
        Assert.Equal(0.5, volley.Slots[0].ReloadLeft);
    }

    [Theory]
    [InlineData(false, 0, 100, 0)]
    [InlineData(true, 0.3, 100, 0)]
    [InlineData(true, 0.05, 100, 1)]
    [InlineData(true, 0, 9.9, 0)]
    [InlineData(true, 0, 10, 1)]
    public void A_shot_needs_the_button_a_loaded_weapon_and_the_energy(bool fire, double reloadLeft, double energy, int expectedRounds)
    {
        var ship = Moving with { Energy = new EnergyBar(energy, 100) };

        var volley = Gunnery.Fire(ship, TestWeapons.Slots(reloadLeft, 0), new WeaponInput(fire, new Vec2(300, 0)), Step);

        Assert.Equal(expectedRounds, volley.Rounds.Count);
        Assert.Equal(expectedRounds == 0 ? energy : energy - 10, volley.Ship.Energy.Amount, 9);
    }

    [Fact]
    public void Every_slot_reloads_on_its_own_clock_and_only_the_first_fires()
    {
        var volley = Gunnery.Fire(Moving, TestWeapons.Slots(0.3, 0.25), new WeaponInput(true, new Vec2(300, 0)), Step);

        Assert.Empty(volley.Rounds);
        Assert.Equal(0.2, volley.Slots[0].ReloadLeft, 9);
        Assert.Equal(0.15, volley.Slots[1].ReloadLeft, 9);
    }

    [Theory]
    [InlineData(0, 0, 0, 1, 0)]
    [InlineData(0, 0, Math.PI / 2, 0, 1)]
    [InlineData(0, -50, 0, 0, -1)]
    public void The_aim_direction_points_from_the_ship_to_the_aim_or_along_the_nose(double aimX, double aimY, double heading, double expectedX, double expectedY)
    {
        var direction = Gunnery.AimDirection(new ShipState(Vec2.Zero, Vec2.Zero, heading), new Vec2(aimX, aimY));

        Assert.Equal(expectedX, direction.X, 9);
        Assert.Equal(expectedY, direction.Y, 9);
    }
}

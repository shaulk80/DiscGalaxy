using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class LoadoutTests
{
    private static readonly Loadout CannonAndMissile = new("test", ["cannon", "missile"]);

    [Theory]
    [InlineData(0, "beam", "beam", "missile")]
    [InlineData(1, "cannon", "cannon", "cannon")]
    [InlineData(2, "beam", "cannon", "missile")]
    [InlineData(-1, "beam", "cannon", "missile")]
    public void Picking_puts_the_weapon_in_the_slot_if_the_ship_has_it(int slot, string weaponId, string expectedFirst, string expectedSecond)
    {
        var picked = CannonAndMissile.Pick(slot, weaponId);

        Assert.Equal([expectedFirst, expectedSecond], picked.Slots);
        Assert.Equal("test", picked.Hull);
        Assert.Equal(["cannon", "missile"], CannonAndMissile.Slots);
    }

    [Fact]
    public void A_starting_loadout_is_the_hull_with_its_starting_weapons()
    {
        var loadout = Loadout.Starting(TestShipParameters.Default);

        Assert.Equal("test", loadout.Hull);
        Assert.Equal(["cannon", "cannon"], loadout.Slots);
    }

    [Fact]
    public void A_picked_loadout_arms_the_ship_in_slot_order()
    {
        var catalog = new WeaponCatalog([TestWeapons.Cannon, TestWeapons.Beam, TestWeapons.Missile]);

        var armed = catalog.Arm(TestShipParameters.Default, CannonAndMissile.Pick(0, "beam").Slots);

        Assert.Equal([TestWeapons.Beam, TestWeapons.Missile], armed.Value);
    }
}

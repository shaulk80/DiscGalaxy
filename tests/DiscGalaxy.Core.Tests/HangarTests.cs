using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class HangarTests
{
    private static readonly HullCatalog TwoHulls = new([TestShipParameters.Default, TestShipParameters.Default with { Id = "other", Name = "Other" }]);

    [Fact]
    public void A_session_starts_with_the_first_hull_and_every_hull_at_its_starting_weapons()
    {
        var hangar = Hangar.Starting(TwoHulls);

        Assert.Equal("test", hangar.Picked);
        Assert.Equal("test", hangar.Current.Hull);
        Assert.Equal(["test", "other"], hangar.Loadouts.Select(loadout => loadout.Hull));
        Assert.All(hangar.Loadouts, loadout => Assert.Equal(["cannon", "cannon"], loadout.Slots));
    }

    [Fact]
    public void Each_hull_keeps_its_own_picks_when_another_is_flown()
    {
        var hangar = Hangar.Starting(TwoHulls).Pick(0, "beam");

        var other = hangar.PickHull("other").Value!.Pick(1, "missile");
        var back = other.PickHull("test").Value!;

        Assert.Equal(["cannon", "missile"], other.Current.Slots);
        Assert.Equal("test", back.Current.Hull);
        Assert.Equal(["beam", "cannon"], back.Current.Slots);
        Assert.Equal(["cannon", "missile"], back.PickHull("other").Value!.Current.Slots);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void A_slot_the_hull_does_not_have_changes_nothing(int slot)
    {
        var hangar = Hangar.Starting(TwoHulls);

        var picked = hangar.Pick(slot, "beam");

        Assert.All(picked.Loadouts, loadout => Assert.Equal(["cannon", "cannon"], loadout.Slots));
    }

    [Fact]
    public void An_unknown_hull_cannot_be_picked()
    {
        var picked = Hangar.Starting(TwoHulls).PickHull("missing");

        Assert.False(picked.IsSuccess);
        Assert.Contains("missing", picked.Error);
    }
}

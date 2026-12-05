using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The set of firing slots as a bit mask: 1 is slot 0 alone, 2 slot 1 alone, 3 both.</summary>
public class ActiveSlotsTests
{
    [Fact]
    public void A_fight_starts_with_the_first_slot_alone()
    {
        var active = ActiveSlots.First;

        Assert.Equal([0], active.Slots(2));
        Assert.False(active.IsCombined);
    }

    [Theory]
    [InlineData(1, 1, 2, 2)]
    [InlineData(3, 0, 2, 1)]
    [InlineData(2, 1, 2, 2)]
    [InlineData(1, 2, 2, 1)]
    [InlineData(1, 3, 4, 8)]
    [InlineData(2, -1, 2, 2)]
    public void Selecting_keeps_only_that_slot_if_the_ship_has_it(int mask, int slot, int slotCount, int expected)
    {
        Assert.Equal(new ActiveSlots(expected), new ActiveSlots(mask).Select(slot, slotCount));
    }

    [Theory]
    [InlineData(1, 1, 2, 3)]
    [InlineData(3, 0, 2, 2)]
    [InlineData(3, 1, 2, 1)]
    [InlineData(1, 0, 2, 1)]
    [InlineData(2, 1, 2, 2)]
    [InlineData(1, 2, 2, 1)]
    [InlineData(1, 3, 4, 9)]
    [InlineData(1, -1, 2, 1)]
    public void Toggling_adds_or_removes_a_slot_but_keeps_the_last_one(int mask, int slot, int slotCount, int expected)
    {
        Assert.Equal(new ActiveSlots(expected), new ActiveSlots(mask).Toggle(slot, slotCount));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(3, true)]
    [InlineData(10, true)]
    public void More_than_one_active_slot_is_combined_fire(int mask, bool expected)
    {
        Assert.Equal(expected, new ActiveSlots(mask).IsCombined);
    }

    [Fact]
    public void The_active_slots_are_listed_lowest_first_within_the_ships_slots()
    {
        Assert.Equal([1, 3], new ActiveSlots(10).Slots(4));
        Assert.Equal([1], new ActiveSlots(10).Slots(2));
    }
}

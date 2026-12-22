using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The player's picks for the custom fight (<see cref="Lineup"/>): at most 3 fighters and 2 gunships, 4 ships in all;
/// the test fighter costs 1, the test gunship 3.
/// </summary>
public class LineupTests
{
    private static Lineup Of(int fighters, int gunships)
    {
        return new Lineup([new LineupEntry(TestEnemies.Fighter with { Cost = 1 }, fighters, 3), new LineupEntry(TestEnemies.Gunship with { Cost = 3 }, gunships, 2)], 4);
    }

    [Fact]
    public void It_counts_its_ships_and_what_they_cost()
    {
        var lineup = Of(2, 1);

        Assert.Equal(3, lineup.Ships);
        Assert.Equal(5, lineup.Cost);
        Assert.Equal(2, lineup.CountOf("fighter"));
        Assert.Equal(0, lineup.CountOf("ghost"));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    public void It_is_empty_without_a_single_ship(int fighters, int gunships, bool empty)
    {
        Assert.Equal(empty, Of(fighters, gunships).IsEmpty);
    }

    [Theory]
    [InlineData(1, 0, "fighter", true)]
    [InlineData(0, 1, "fighter", true)]
    [InlineData(3, 0, "fighter", false)]
    [InlineData(3, 0, "gunship", true)]
    [InlineData(2, 2, "fighter", false)]
    [InlineData(1, 0, "ghost", false)]
    public void A_ship_is_added_until_its_kind_or_the_lineup_is_full(int fighters, int gunships, string enemy, bool added)
    {
        var lineup = Of(fighters, gunships);

        var changed = lineup.Add(enemy);

        Assert.Equal(added, lineup.CanAdd(enemy));
        Assert.Equal(lineup.Ships + (added ? 1 : 0), changed.Ships);
        Assert.Equal(lineup.CountOf(enemy) + (added ? 1 : 0), changed.CountOf(enemy));
    }

    [Theory]
    [InlineData(2, 0, "fighter", true)]
    [InlineData(1, 1, "gunship", true)]
    [InlineData(2, 0, "gunship", false)]
    [InlineData(1, 0, "fighter", true)]
    [InlineData(2, 0, "ghost", false)]
    public void A_ship_is_removed_unless_there_is_none_of_its_kind(int fighters, int gunships, string enemy, bool removed)
    {
        var lineup = Of(fighters, gunships);

        var changed = lineup.Remove(enemy);

        Assert.Equal(removed, lineup.CanRemove(enemy));
        Assert.Equal(lineup.Ships - (removed ? 1 : 0), changed.Ships);
        Assert.Equal(lineup.CountOf(enemy) - (removed ? 1 : 0), changed.CountOf(enemy));
    }
}

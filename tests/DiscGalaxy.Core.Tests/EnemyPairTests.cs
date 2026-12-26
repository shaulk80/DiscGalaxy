using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Two of a kind, which only the custom fight brings, must not look like one ship. They used to end up as one sprite for up
/// to 43 s (decisions 0054 and 0063); flown with the game's data against a ship that cannot be lost.
/// </summary>
public class EnemyPairTests
{
    private const double Step = 1.0 / 60;

    private const double Seconds = 45;

    /// <summary>The gunship's hull is 124 px across: nearer than this, two that face the ship lie on each other.</summary>
    private const double GunshipWidth = 124;

    /// <summary>Two of the smaller ships whose centers are nearer than this look like one.</summary>
    private const double StackDistance = 60;

    /// <summary>Slower than this, in pixels a second, a gunship looks as if it stands still.</summary>
    private const double Resting = 30;

    /// <summary>They may cross while they fly, and so meet for a moment.</summary>
    private const double MaxSecondsTogether = 1;

    /// <summary>The longest two of the smaller ships may lie on each other: a marksman stands about as long on a spot, and another may drift over it.</summary>
    private const double MaxSecondsStacked = 2;

    /// <summary>Owner's hand test: two gunships that hold off came to rest on one spot. A still ship and one that circles at full thrust, each with a few starts.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0.4)]
    public void Two_gunships_do_not_rest_on_each_other(double thrust, double turn)
    {
        var input = ShipInput.None with { Thrust = thrust, Turn = turn };

        Assert.All(Enumerable.Range(1, 4), seed => Assert.InRange(LongestTogether("brakk-gunship", Difficulty.Easy, seed, input, Rest), 0, MaxSecondsTogether));
    }

    /// <summary>The ships that circle fly aside from each other, and two marksmen do not jump to one spot.</summary>
    [Theory]
    [InlineData("choir-minelayer")]
    [InlineData("choir-verger")]
    [InlineData("skarn-stalker")]
    [InlineData("skarn-marksman")]
    public void Two_of_the_ships_that_circle_do_not_fly_as_one(string enemy)
    {
        ShipInput[] inputs = [ShipInput.None, ShipInput.None with { Thrust = 1, Turn = 0.4 }];

        Assert.All(inputs, input => Assert.All(Enum.GetValues<Difficulty>(), difficulty => Assert.All(
            Enumerable.Range(1, 3),
            seed => Assert.InRange(LongestTogether(enemy, difficulty, seed, input, Stack), 0, MaxSecondsStacked))));
    }

    private static bool Rest(Enemy one, Enemy other)
    {
        return one.Velocity.Length < Resting && other.Velocity.Length < Resting && (one.Position - other.Position).Length < GunshipWidth;
    }

    private static bool Stack(Enemy one, Enemy other)
    {
        return (one.Position - other.Position).Length < StackDistance;
    }

    /// <summary>The longest time without a break, in seconds, that the two are together.</summary>
    private static double LongestTogether(string enemy, Difficulty difficulty, int seed, ShipInput input, Func<Enemy, Enemy, bool> areTogether)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var fight = Fight.Start(ship, [], Pair(enemy, difficulty, seed, arena));
        var together = 0.0;
        var longest = 0.0;
        while (fight.Seconds < Seconds)
        {
            fight = fight.Step(input, WeaponInput.None, ship, arena, Step).Fight;
            var pair = fight.Targets.OfType<Enemy>().ToList();
            together = areTogether(pair[0], pair[1]) ? together + Step : 0;
            longest = Math.Max(longest, together);
        }

        return longest;
    }

    /// <summary>Two of the kind, where the custom fight starts them.</summary>
    private static IReadOnlyList<ITarget> Pair(string enemy, Difficulty difficulty, int seed, ArenaLayout arena)
    {
        var catalog = GameDataFiles.Enemies().At(difficulty).Value!;
        var fights = GameDataFiles.Fights();
        var start = fights.StartingLineup(catalog)!;
        var pair = start with { Entries = [.. start.Entries.Select(entry => entry with { Count = entry.Kind.Id == enemy ? 2 : 0 })] };
        return fights.Fights.Single(plan => plan.Custom is not null).Targets(arena, catalog, seed, pair).Value!;
    }
}

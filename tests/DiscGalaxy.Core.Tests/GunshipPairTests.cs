using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Owner's hand test of the custom fight: two gunships come in on one line and used to end up as one sprite, for up to
/// 40 s. They slide aside from each other (decision 0054); flown with the game's data against a ship that cannot be lost.
/// </summary>
public class GunshipPairTests
{
    private const string Gunship = "brakk-gunship";

    private const double Step = 1.0 / 60;

    private const double Seconds = 45;

    /// <summary>The hull is 124 px across: nearer than this, two that face the ship lie on each other.</summary>
    private const double HullWidth = 124;

    /// <summary>Slower than this, in pixels a second, a gunship looks as if it stands still.</summary>
    private const double Resting = 30;

    /// <summary>They may cross while they fly, and so meet for a moment.</summary>
    private const double MaxSecondsTogether = 1;

    /// <summary>A still ship and one that circles at full thrust, each with a few starts.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0.4)]
    public void Two_gunships_do_not_rest_on_each_other(double thrust, double turn)
    {
        var input = ShipInput.None with { Thrust = thrust, Turn = turn };

        Assert.All(Enumerable.Range(1, 4), seed => Assert.InRange(LongestTogether(seed, input), 0, MaxSecondsTogether));
    }

    /// <summary>The longest time without a break that both rest nearer to each other than their hull's width.</summary>
    private static double LongestTogether(int seed, ShipInput input)
    {
        var arena = GameDataFiles.Arena();
        var catalog = GameDataFiles.Enemies();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var fights = GameDataFiles.Fights();
        var start = fights.StartingLineup(catalog)!;
        var pair = start with { Entries = [.. start.Entries.Select(entry => entry with { Count = entry.Kind.Id == Gunship ? 2 : 0 })] };
        var fight = Fight.Start(ship, [], fights.Fights.Single(plan => plan.Custom is not null).Targets(arena, catalog, seed, pair).Value!);
        var together = 0.0;
        var longest = 0.0;
        while (fight.Seconds < Seconds)
        {
            fight = fight.Step(input, WeaponInput.None, ship, arena, Step).Fight;
            var gunships = fight.Targets.OfType<Enemy>().ToList();
            var resting = gunships.All(gunship => gunship.Velocity.Length < Resting) && (gunships[0].Position - gunships[1].Position).Length < HullWidth;
            together = resting ? together + Step : 0;
            longest = Math.Max(longest, together);
        }

        return longest;
    }
}

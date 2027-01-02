using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// How many of a pirate swarm fire on its first pass (decision 0077): in the run-in mates nearer than its spacing push
/// each other's noses off the lead point, so a smaller spacing at a harder level lets more of them fire.
/// </summary>
public class PirateFirstPassTests
{
    /// <summary>Long enough for the first run-in of every pirate to end.</summary>
    private const double Seconds = 6;

    /// <summary>
    /// Against a ship that stays still, from the fights' own start. Three in a row gain nothing on Normal: the outer two are pushed
    /// off alike until the spacing is under 60. Against a moving ship more of them fire there, too.
    /// </summary>
    [Theory]
    [InlineData("pirate-swarm", Difficulty.Easy, 2)]
    [InlineData("pirate-swarm", Difficulty.Normal, 3)]
    [InlineData("pirate-swarm", Difficulty.Hard, 5)]
    [InlineData("gunship-escort", Difficulty.Easy, 1)]
    [InlineData("gunship-escort", Difficulty.Normal, 1)]
    [InlineData("gunship-escort", Difficulty.Hard, 3)]
    public void A_harder_level_lets_more_pirates_fire_on_the_first_pass(string fightId, Difficulty difficulty, int expected)
    {
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };

        var steps = ScriptedFights.Flown(fightId, ship, difficulty, Seconds, _ => ShipInput.None);

        var firstPasses = Enumerable.Range(0, steps[0].Fight.Targets.Count)
            .Select(index => steps.Select(step => (Enemy)step.Fight.Targets[index]).TakeWhile(enemy => enemy.CurrentPhase.RunIn is not null).ToList())
            .Where(pass => pass.Count > 0)
            .ToList();
        Assert.All(firstPasses, pass => Assert.True(pass.Count < steps.Count, "a first pass did not end"));
        Assert.Equal(expected, firstPasses.Count(pass => pass.Any(pirate => pirate.Gun.Firing)));
    }
}

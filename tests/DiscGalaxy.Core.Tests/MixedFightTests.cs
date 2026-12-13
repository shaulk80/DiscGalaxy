using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The mixed fights of game/data/fights.json (decision 0023); how their swarms fly is in <see cref="SwarmFightTests"/>.</summary>
public class MixedFightTests
{
    [Fact]
    public void The_game_has_three_or_four_mixed_fights()
    {
        var mixed = GameDataFiles.Fights().Fights.Count(fight => fight.Group == FightGroup.Mixed);

        Assert.InRange(mixed, 3, 4);
    }
}

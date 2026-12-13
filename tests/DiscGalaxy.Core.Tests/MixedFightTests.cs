using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The mixed fights of game/data/fights.json flown for a minute at 60 steps a second with the game's ship, arena and
/// enemies, the ship's hull made too large to lose and its guns silent, so every enemy flies the whole minute.
/// </summary>
public class MixedFightTests
{
    private const double Step = 1.0 / 60;

    private const int Steps = 60 * 60;

    /// <summary>Each mixed fight, against a ship that stays still and one that circles at full thrust.</summary>
    public static TheoryData<string, double, double> Runs()
    {
        var data = new TheoryData<string, double, double>();
        foreach (var fight in GameDataFiles.Fights().Fights.Where(fight => fight.Group == FightGroup.Mixed))
        {
            data.Add(fight.Id, 0, 0);
            data.Add(fight.Id, 1, 0.4);
        }

        return data;
    }

    [Fact]
    public void The_game_has_three_or_four_mixed_fights()
    {
        Assert.InRange(Runs().Count / 2, 3, 4);
    }

    /// <summary>
    /// Hulls of two kinds of enemy overlap at the end of at most 1 in 100 steps: they steer around each other and bump
    /// apart when they still meet (in the run that set this, at most 7 of 3600 steps; without the bumps, up to 126).
    /// </summary>
    [Theory]
    [MemberData(nameof(Runs))]
    public void Enemies_of_different_kinds_keep_out_of_each_others_way(string id, double thrust, double turn)
    {
        var overlaps = Overlaps(id, ShipInput.None with { Thrust = thrust, Turn = turn });

        Assert.True(overlaps <= Steps / 100, $"{overlaps} of {Steps} steps with two hulls overlapping");
    }

    private static int Overlaps(string id, ShipInput flight)
    {
        var arena = GameDataFiles.Arena();
        var ship = GameDataFiles.Ship() with { HullPoints = 1e9 };
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == id);
        var fight = Fight.Start(ship, [], plan.Targets(arena, GameDataFiles.Enemies()).Value!);
        var overlaps = 0;
        for (var step = 0; step < Steps; step++)
        {
            fight = fight.Step(flight, WeaponInput.None, ship, arena, Step).Fight;
            overlaps += AnyOverlap([.. fight.Targets.OfType<Enemy>().Where(enemy => !enemy.IsBroken)]) ? 1 : 0;
        }

        return overlaps;
    }

    /// <summary>True when the hulls of two enemies of different kinds overlap.</summary>
    private static bool AnyOverlap(IReadOnlyList<Enemy> enemies)
    {
        for (var first = 0; first < enemies.Count; first++)
        {
            for (var second = first + 1; second < enemies.Count; second++)
            {
                var differentKinds = enemies[first].Kind.Id != enemies[second].Kind.Id;
                if (differentKinds && HullOverlap.Between(enemies[first].Outline, enemies[second].Outline) is not null)
                {
                    return true;
                }
            }
        }

        return false;
    }
}

using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The mixed fights of game/data/fights.json (decisions 0023 and 0052), with the game's values, the ship's hull made too
/// large to lose and its guns silent; how their swarms fly is in <see cref="SwarmFightTests"/>.
/// </summary>
public class MixedFightTests
{
    private const double Step = 1.0 / 60;

    private const double Seconds = 40;

    public static TheoryData<string, Difficulty> FightsAndLevels()
    {
        var data = new TheoryData<string, Difficulty>();
        foreach (var fight in GameDataFiles.Fights().Fights.Where(fight => fight.Group == FightGroup.Mixed))
        {
            foreach (var difficulty in Enum.GetValues<Difficulty>())
            {
                data.Add(fight.Id, difficulty);
            }
        }

        return data;
    }

    private static ShipParameters SturdyShip()
    {
        return GameDataFiles.Ship() with { HullPoints = 10_000 };
    }

    private static Fight Started(string id, Difficulty difficulty)
    {
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Id == id);
        return Fight.Start(SturdyShip(), [], plan.Targets(GameDataFiles.Arena(), GameDataFiles.Enemies().At(difficulty).Value!).Value!);
    }

    private static Fight Next(Fight fight)
    {
        return fight.Step(ShipInput.None, WeaponInput.None, SturdyShip(), GameDataFiles.Arena(), Step).Fight;
    }

    /// <summary>No kind is kept from its attack by the others: each hurts a still ship.</summary>
    [Theory]
    [MemberData(nameof(FightsAndLevels))]
    public void Every_kind_of_a_mix_hurts_a_still_ship(string id, Difficulty difficulty)
    {
        var fight = Started(id, difficulty);
        var kinds = fight.Targets.OfType<Enemy>().Select(enemy => enemy.Kind.Id).Distinct().Order().ToList();

        while (fight.Seconds < Seconds)
        {
            fight = Next(fight);
        }

        Assert.Equal(kinds, fight.Damage.Entries.Select(entry => entry.Source.Kind!.Id).Distinct().Order());
    }

    /// <summary>The menders mend the raider as well: one of them links to it before its own repair is done.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void The_menders_mend_a_hurt_raider(Difficulty difficulty)
    {
        const double Damage = 50;
        var fight = Started("raider-menders", difficulty);
        var raider = fight.Targets.ToList().FindIndex(target => target is Enemy { Kind.Id: "rustborn-raider" });
        fight = fight with { Targets = [.. fight.Targets.Select((target, index) => index == raider ? target.Damaged(Damage) : target)] };
        var linked = false;

        while (fight.Seconds < Seconds && !linked)
        {
            fight = Next(fight);
            linked = Mending.Links(fight.Targets).Any(link => link.Patient == raider);
        }

        Assert.True(linked, $"No mender linked to the raider in {Seconds} s.");
    }
}

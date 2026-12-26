using System.Globalization;
using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The mixed fights of game/data/fights.json (decisions 0023, 0052 and 0063) and lineups only its custom fight brings (0053), with the game's values, the ship's hull made too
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
        ExpectEveryKindHurtsTheShip(Started(id, difficulty));
    }

    /// <summary>Lineups no other fight has: two heavy ships, pairs of each large kind, a full swarm, menders with nobody else, the Choir and the Skarn together, and one ship alone.</summary>
    [Theory]
    [InlineData("brakk-gunship 1, brakk-mortar 1")]
    [InlineData("brakk-gunship 2, brakk-mortar 2, rustborn-raider 2, pirate-rocket-boat 2")]
    [InlineData("pirate 6, pirate-rocket-boat 2")]
    [InlineData("rustborn-mender 4")]
    [InlineData("choir-minelayer 2, choir-verger 2, skarn-stalker 2, skarn-marksman 2")]
    [InlineData("choir-verger 1, skarn-marksman 1, rustborn-mender 2")]
    [InlineData("rustborn-mender 1")]
    [InlineData("pirate 1")]
    public void Every_kind_of_a_custom_lineup_hurts_a_still_ship(string picks)
    {
        Assert.All(Enum.GetValues<Difficulty>(), difficulty => ExpectEveryKindHurtsTheShip(StartedCustom(picks, difficulty)));
    }

    /// <param name="picks">Kinds and counts, such as "pirate 6, brakk-mortar 1".</param>
    private static Fight StartedCustom(string picks, Difficulty difficulty)
    {
        var catalog = GameDataFiles.Enemies().At(difficulty).Value!;
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Custom is not null);
        var counts = picks.Split(", ").Select(pick => pick.Split(' ')).ToDictionary(pick => pick[0], pick => int.Parse(pick[1], CultureInfo.InvariantCulture));
        var start = plan.Custom!.StartingLineup(catalog);
        var lineup = start with { Entries = [.. start.Entries.Select(entry => entry with { Count = counts.GetValueOrDefault(entry.Kind.Id) })] };
        var targets = plan.Targets(GameDataFiles.Arena(), catalog, seed: 1, lineup).Value!;
        Assert.Equal(counts.Values.Sum(), targets.Count);
        return Fight.Start(SturdyShip(), [], targets);
    }

    private static void ExpectEveryKindHurtsTheShip(Fight fight)
    {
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

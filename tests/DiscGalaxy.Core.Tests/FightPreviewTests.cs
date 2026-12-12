using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// How the session screen lists the fights (<see cref="FightList.Preview"/>): by group, each with what it brings, in an
/// arena with one asteroid at (300, 0), two practice drones and one practice turret.
/// </summary>
public class FightPreviewTests
{
    private const string Training = """{ "id": "training", "name": "Training", "drones": true }""";

    private const string Fighters = """{ "id": "fighters", "name": "Fighters", "enemies": [ { "enemy": "fighter", "x": -500, "y": 0, "count": 3, "spread": 50 } ] }""";

    private const string Gunship = """{ "id": "gunship", "name": "Gunship", "enemies": [ { "enemy": "gunship", "x": 0, "y": -500 } ] }""";

    private const string Mixed = """
        { "id": "mixed", "name": "Mixed", "enemies": [
          { "enemy": "fighter", "x": -500, "y": 0, "count": 2, "spread": 50 },
          { "enemy": "gunship", "x": 0, "y": -500 },
          { "enemy": "fighter", "x": 0, "y": 500 }
        ] }
        """;

    private static readonly ArenaLayout Arena = TestArenas.OneAsteroid with
    {
        Drones =
        [
            new DronePlacement(0, 300, 10, 20),
            new DronePlacement(0, -300, 10, 20),
            new DronePlacement(-300, 0, 10, 20, Gun: TestGuns.Gun),
        ],
    };

    private static readonly EnemyCatalog Catalog = new([TestEnemies.Fighter, TestEnemies.Gunship]);

    private static FightList Parse(params string[] fights)
    {
        var list = FightList.Parse($$"""{ "fights": [ {{string.Join(", ", fights)}} ] }""", Arena, Catalog);
        Assert.True(list.IsSuccess, list.Error);
        return list.Value!;
    }

    [Theory]
    [InlineData(Training, FightGroup.Training)]
    [InlineData(Fighters, FightGroup.SingleEnemy)]
    [InlineData(Gunship, FightGroup.SingleEnemy)]
    [InlineData(Mixed, FightGroup.Mixed)]
    public void A_fight_is_grouped_by_what_it_brings(string fight, FightGroup expected)
    {
        Assert.Equal(expected, Parse(fight).Fights[0].Group);
    }

    [Fact]
    public void The_preview_lists_the_groups_in_order_and_leaves_out_empty_ones()
    {
        var groups = Parse(Gunship, Training, Fighters).Preview(Arena, Catalog);

        Assert.Equal([FightGroup.Training, FightGroup.SingleEnemy], groups.Select(group => group.Group));
        Assert.Equal(["gunship", "fighters"], groups[1].Fights.Select(preview => preview.Fight.Id));
    }

    [Fact]
    public void A_training_fight_brings_the_drones_then_the_turrets()
    {
        var roster = Parse(Training).Preview(Arena, Catalog)[0].Fights[0].Roster;

        Assert.Equal([new RosterLine(RosterShip.Drone, 2), new RosterLine(RosterShip.Turret, 1)], roster);
    }

    [Fact]
    public void A_mixed_fight_counts_each_kind_of_enemy_once_in_the_order_they_first_appear()
    {
        var roster = Parse(Mixed).Fights[0].Roster(Arena, Catalog);

        Assert.Equal([new RosterLine(RosterShip.Enemy, 3, TestEnemies.Fighter), new RosterLine(RosterShip.Enemy, 1, TestEnemies.Gunship)], roster);
    }

    [Fact]
    public void Training_without_turrets_leaves_out_the_turret_line()
    {
        var arena = Arena with { Drones = [Arena.Drones[0]] };

        var roster = Parse(Training).Fights[0].Roster(arena, Catalog);

        Assert.Equal([new RosterLine(RosterShip.Drone, 1)], roster);
    }

    [Fact]
    public void Without_an_id_the_first_fight_listed_is_picked_even_when_the_file_has_another_first()
    {
        Assert.Equal("training", Parse(Mixed, Gunship, Training).Find(null).Id);
    }
}

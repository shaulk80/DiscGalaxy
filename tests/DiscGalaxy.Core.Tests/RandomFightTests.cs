using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// Random fights (<see cref="RandomFight"/>, decision 0024) in an arena of radius 1000 with one asteroid at (300, 0):
/// the test fighter costs 1, the test gunship 3.
/// </summary>
public class RandomFightTests
{
    private static readonly ArenaLayout Arena = TestArenas.OneAsteroid;

    private static readonly EnemyCatalog Catalog = new([TestEnemies.Fighter with { Cost = 1 }, TestEnemies.Gunship with { Cost = 3 }]);

    /// <summary>Budget 4, groups 400 to 800 px out and 300 px apart; at most 3 fighters and 1 gunship.</summary>
    private const string Random = """
        { "id": "random", "name": "Random", "random": {
          "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40,
          "kinds": [ { "enemy": "fighter", "most": 3 }, { "enemy": "gunship", "most": 1 } ]
        } }
        """;

    private static FightPlan Parse(string fight)
    {
        var list = FightList.Parse($$"""{ "fights": [ {{fight}} ] }""", Arena, Catalog);
        Assert.True(list.IsSuccess, list.Error);
        return list.Value!.Fights[0];
    }

    private static IReadOnlyList<Enemy> Draw(FightPlan plan, int seed, ArenaLayout arena, EnemyCatalog catalog)
    {
        var targets = plan.Targets(arena, catalog, seed);
        Assert.True(targets.IsSuccess, targets.Error);
        return [.. targets.Value!.Cast<Enemy>()];
    }

    [Fact]
    public void A_random_fight_is_in_the_random_group_and_previews_each_kind_up_to_its_most()
    {
        var plan = Parse(Random);

        Assert.Equal(FightGroup.Random, plan.Group);
        var roster = plan.Roster(Arena, Catalog);
        Assert.Equal(["fighter", "gunship"], roster.Select(line => line.Kind?.Id));
        Assert.Equal([3, 1], roster.Select(line => line.Count));
        Assert.All(roster, line => Assert.True(line.UpTo));
    }

    [Fact]
    public void The_same_seed_draws_the_same_fight()
    {
        var plan = Parse(Random);

        var first = Draw(plan, 1234, Arena, Catalog);
        var again = Draw(plan, 1234, Arena, Catalog);

        Assert.Equal(first.Select(enemy => enemy.Position), again.Select(enemy => enemy.Position));
        Assert.Equal(first.Select(enemy => enemy.Kind.Id), again.Select(enemy => enemy.Kind.Id));
    }

    /// <summary>A budget of 4 buys the gunship and a fighter, or three fighters and nothing more (the gunship's 3 no longer fits the 1 left).</summary>
    [Fact]
    public void Every_draw_spends_the_budget_until_nothing_fits_and_keeps_to_each_kinds_most()
    {
        var plan = Parse(Random);

        var mixes = Enumerable.Range(0, 200).Select(seed => Mix(Draw(plan, seed, Arena, Catalog))).Distinct().Order().ToList();

        Assert.Equal(["fighter x1, gunship x1", "fighter x3"], mixes);
    }

    /// <summary>With fighters in pairs, the 1 left beside the gunship buys no lone fighter, and a third one never comes.</summary>
    [Fact]
    public void A_kind_with_a_pack_comes_only_in_whole_packs()
    {
        var plan = Parse(Random.Replace("\"most\": 3", "\"most\": 3, \"pack\": 2", StringComparison.Ordinal));

        var mixes = Enumerable.Range(0, 200).Select(seed => Mix(Draw(plan, seed, Arena, Catalog))).Distinct().Order().ToList();

        Assert.Equal(["fighter x2", "gunship x1"], mixes);
    }

    [Fact]
    public void Every_group_starts_between_nearest_and_farthest_and_apart_from_the_others()
    {
        var plan = Parse(Random);

        foreach (var seed in Enumerable.Range(0, 200))
        {
            var enemies = Draw(plan, seed, Arena, Catalog);
            var fighters = enemies.Where(enemy => enemy.Kind.Id == "fighter").ToList();
            var middle = fighters[fighters.Count / 2].Position;
            Assert.InRange(middle.Length, 400, 800);
            var gunships = enemies.Where(enemy => enemy.Kind.Id == "gunship").ToList();
            Assert.All(fighters, fighter => Assert.All(gunships, gunship => Assert.True((fighter.Position - gunship.Position).Length >= 300)));
        }
    }

    /// <summary>
    /// The game's random fight over many seeds: each draws, spends no more than the budget, keeps to each kind's most,
    /// brings at least two kinds and the menders only as a pair, starts every enemy at least the nearest distance less a
    /// row's half width from the ship, and over all seeds brings every kind with a cost and many mixes.
    /// </summary>
    [Fact]
    public void The_games_random_fight_draws_within_its_rules_for_every_seed()
    {
        var arena = GameDataFiles.Arena();
        var catalog = GameDataFiles.Enemies();
        var plan = GameDataFiles.Fights().Fights.Single(fight => fight.Random is not null);
        var rules = plan.Random!;
        var mixes = new HashSet<string>();
        var seen = new HashSet<string>();

        foreach (var seed in Enumerable.Range(0, 1000))
        {
            var enemies = Draw(plan, seed, arena, catalog);
            Assert.True(enemies.Select(enemy => enemy.Kind.Id).Distinct().Count() >= 2, $"seed {seed}: {Mix(enemies)}");
            Assert.NotEqual(1, enemies.Count(enemy => enemy.Kind.Id == "rustborn-mender"));
            seen.UnionWith(enemies.Select(enemy => enemy.Kind.Id));
            Assert.True(enemies.Sum(enemy => enemy.Kind.Cost ?? 0) <= rules.Budget, $"seed {seed} overspends");
            Assert.All(rules.Kinds, kind => Assert.True(enemies.Count(enemy => enemy.Kind.Id == kind.Enemy) <= kind.Most, $"seed {seed}: too many {kind.Enemy}"));
            Assert.All(enemies, enemy => Assert.True(enemy.Position.Length >= rules.Nearest - rules.Spread, $"seed {seed}: an enemy starts {enemy.Position.Length:0} px out"));
            mixes.Add(Mix(enemies));
        }

        Assert.Equal(catalog.Enemies.Where(kind => kind.Cost is not null).Select(kind => kind.Id).Order(), seen.Order());
        Assert.True(mixes.Count >= 30, $"only {string.Join("; ", mixes)}");
    }

    [Theory]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "ghost", "most": 1 } ] }""", "'fights[0].random.kinds[0].enemy' names 'ghost', which enemy data does not have.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "raider", "most": 1 } ] }""", "'fights[0].random.kinds[0].enemy' names 'raider', which has no 'cost' in enemy data.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 0 } ] }""", "'fights[0].random.kinds[0].most' must be a number of at least 1.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 1 }, { "enemy": "fighter", "most": 2 } ] }""", "'fights[0].random.kinds' lists 'fighter' more than once.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [] }""", "'fights[0].random.kinds' must be a list of at least one kind.")]
    [InlineData("""{ "budget": 2, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "gunship", "most": 1 } ] }""", "'fights[0].random.budget' must pay for at least one enemy of its kinds, or one pack.")]
    [InlineData("""{ "budget": 1, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 2, "pack": 2 } ] }""", "'fights[0].random.budget' must pay for at least one enemy of its kinds, or one pack.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 2, "pack": 0 } ] }""", "'fights[0].random.kinds[0].pack' must be a number of at least 1.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 1, "pack": 2 } ] }""", "'fights[0].random.kinds[0].most' must be a number of at least 2.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 1000, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 1 } ] }""", "'fights[0].random.farthest' must be less than the arena's radius.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 300, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 1 } ] }""", "'fights[0].random.farthest' must be a number of at least 400.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 0, "kinds": [ { "enemy": "fighter", "most": 1 } ] }""", "'fights[0].random.spread' must be a positive number.")]
    [InlineData("""{ "budget": 4, "nearest": 400, "farthest": 800, "apart": 3000, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 1 }, { "enemy": "gunship", "most": 1 } ] }""", "'fights[0].random': seed 0 found no clear start for 1 of 'gunship' in 200 tries.")]
    public void A_random_fight_with_bad_rules_is_refused_with_its_name(string rules, string message)
    {
        var catalog = new EnemyCatalog([.. Catalog.Enemies, TestEnemies.Raider]);

        var list = FightList.Parse($$"""{ "fights": [ { "id": "r", "name": "R", "random": {{rules}} } ] }""", Arena, catalog);

        Assert.Equal($"Fight data: {message}", list.Error);
    }

    [Fact]
    public void A_random_fight_that_also_brings_drones_is_refused()
    {
        var json = """{ "fights": [ { "id": "r", "name": "R", "drones": true, "random": { "budget": 4, "nearest": 400, "farthest": 800, "apart": 300, "spread": 40, "kinds": [ { "enemy": "fighter", "most": 1 } ] } } ] }""";

        var list = FightList.Parse(json, Arena, Catalog);

        Assert.Equal("Fight data: 'fights[0]' must leave out 'drones' and 'enemies': a 'random' fight draws its enemies.", list.Error);
    }

    [Fact]
    public void A_negative_cost_is_refused()
    {
        var file = new DataFile("fighter.json", System.Text.Json.JsonSerializer.Serialize(TestEnemies.Fighter with { Cost = -1 }));

        Assert.Equal("Enemy file fighter.json: 'cost' must be a positive number.", EnemyCatalog.Parse([file]).Error);
    }

    /// <summary>The kinds and counts of a drawn fight, such as "fighter x1, gunship x1".</summary>
    private static string Mix(IReadOnlyList<Enemy> enemies)
    {
        return string.Join(", ", enemies.GroupBy(enemy => enemy.Kind.Id).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Key} x{group.Count()}"));
    }
}

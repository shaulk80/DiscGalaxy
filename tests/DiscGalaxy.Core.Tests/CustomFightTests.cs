using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The custom fight (<see cref="CustomFight"/>, decision 0053) in an arena of radius 1000 with one asteroid at (300, 0):
/// the test fighter costs 1, the test gunship 3.
/// </summary>
public class CustomFightTests
{
    private static readonly ArenaLayout Arena = TestArenas.OneAsteroid;

    private static readonly EnemyCatalog Catalog = new([TestEnemies.Fighter with { Cost = 1 }, TestEnemies.Gunship with { Cost = 3 }]);

    /// <summary>At most 4 ships: up to 3 fighters, one of them picked at the start, and a gunship.</summary>
    private const string Custom = """
        { "id": "custom", "name": "Custom", "custom": {
          "most": 4, "nearest": 400, "farthest": 800, "apart": 300,
          "kinds": [ { "enemy": "fighter", "most": 3, "start": 1, "spread": 100 }, { "enemy": "gunship", "most": 1 } ]
        } }
        """;

    private static FightList Parse(string fight)
    {
        var list = FightList.Parse($$"""{ "fights": [ {{fight}} ] }""", Arena, Catalog);
        Assert.True(list.IsSuccess, list.Error);
        return list.Value!;
    }

    private static IReadOnlyList<Enemy> Draw(FightPlan plan, int seed, Lineup? lineup)
    {
        var targets = plan.Targets(Arena, Catalog, seed, lineup);
        Assert.True(targets.IsSuccess, targets.Error);
        return [.. targets.Value!.Cast<Enemy>()];
    }

    [Fact]
    public void It_is_listed_with_the_random_fights_and_previews_each_kind_up_to_its_most()
    {
        var plan = Parse(Custom).Fights[0];

        Assert.Equal(FightGroup.Random, plan.Group);
        Assert.True(plan.HasRandomStarts);
        Assert.Equal([new RosterLine(RosterShip.Enemy, 3, Catalog.Enemies[0], UpTo: true), new RosterLine(RosterShip.Enemy, 1, Catalog.Enemies[1], UpTo: true)], plan.Roster(Arena, Catalog));
    }

    [Fact]
    public void Without_a_lineup_it_brings_the_one_a_session_starts_with()
    {
        var list = Parse(Custom);

        Assert.Equal([1, 0], list.StartingLineup(Catalog)!.Entries.Select(entry => entry.Count));
        Assert.Equal(["fighter"], Draw(list.Fights[0], 1, null).Select(enemy => enemy.Kind.Id));
    }

    [Fact]
    public void It_brings_the_lineup_at_starts_within_the_rules_that_the_seed_decides()
    {
        var list = Parse(Custom);
        var lineup = list.StartingLineup(Catalog)!.Add("fighter").Add("gunship");

        var starts = Enumerable.Range(0, 100).Select(seed => Draw(list.Fights[0], seed, lineup)).ToList();

        Assert.All(starts, enemies =>
        {
            Assert.Equal(["fighter", "fighter", "gunship"], enemies.Select(enemy => enemy.Kind.Id));
            Assert.InRange(((enemies[0].Position + enemies[1].Position) * 0.5).Length, 400, 800);
            Assert.InRange(enemies[2].Position.Length, 400, 800);
            Assert.All(enemies.Take(2), fighter => Assert.True((fighter.Position - enemies[2].Position).Length >= 300));
        });
        Assert.Equal(starts[7].Select(enemy => enemy.Position), Draw(list.Fights[0], 7, lineup).Select(enemy => enemy.Position));
        Assert.Equal(100, starts.Select(enemies => enemies[0].Position).Distinct().Count());
    }

    [Fact]
    public void An_empty_lineup_is_refused()
    {
        var list = Parse(Custom);

        var targets = list.Fights[0].Targets(Arena, Catalog, 1, list.StartingLineup(Catalog)!.Remove("fighter"));

        Assert.Equal("Fight data: 'custom' has no ships in its lineup.", targets.Error);
    }

    [Fact]
    public void A_list_without_a_custom_or_random_fight_has_no_lineup_and_no_budget()
    {
        var list = Parse("""{ "id": "gunship", "name": "Gunship", "enemies": [ { "enemy": "gunship", "x": 0, "y": -500 } ] }""");

        Assert.Null(list.StartingLineup(Catalog));
        Assert.Null(list.RandomBudget);
    }

    /// <summary>
    /// Every lineup the game's custom fight allows finds a start for all its ships, with no two of them overlapping. It
    /// offers every kind with a cost; one without is new and joins the random and the custom fight together.
    /// </summary>
    [Fact]
    public void Every_lineup_of_the_games_custom_fight_finds_its_starts()
    {
        var arena = GameDataFiles.Arena();
        var catalog = GameDataFiles.Enemies();
        var fights = GameDataFiles.Fights();
        var plan = fights.Fights.Single(fight => fight.Custom is not null);
        var lineups = AllLineups(fights.StartingLineup(catalog)!);

        Assert.Equal(catalog.Enemies.Where(kind => kind.Cost is not null).Select(kind => kind.Id).Order(), plan.Custom!.Kinds.Select(kind => kind.Enemy).Order());
        Assert.Equal(11, fights.RandomBudget);
        Assert.True(lineups.Count > 20_000, $"only {lineups.Count} lineups");
        foreach (var (lineup, index) in lineups.Select((lineup, index) => (lineup, index)))
        {
            foreach (var seed in Enumerable.Range(index * SeedsPerLineup, SeedsPerLineup))
            {
                var targets = plan.Targets(arena, catalog, seed, lineup);
                Assert.True(targets.IsSuccess, targets.Error);
                var enemies = targets.Value!.Cast<Enemy>().ToList();
                Assert.Equal(lineup.Ships, enemies.Count);
                Assert.False(AnyOverlap(enemies), $"seed {seed}: two ships overlap");
            }
        }
    }

    private const int SeedsPerLineup = 1;

    [Theory]
    [InlineData("""{ "most": 0, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [ { "enemy": "fighter", "most": 1, "start": 1 } ] }""", "'fights[0].custom.most' must be a number of at least 1.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 300, "apart": 300, "kinds": [ { "enemy": "fighter", "most": 1, "start": 1 } ] }""", "'fights[0].custom.farthest' must be a number of at least 400.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [] }""", "'fights[0].custom.kinds' must be a list of at least one kind.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [ { "enemy": "ghost", "most": 1, "start": 1 } ] }""", "'fights[0].custom.kinds[0].enemy' names 'ghost', which enemy data does not have.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [ { "enemy": "fighter", "most": 0 } ] }""", "'fights[0].custom.kinds[0].most' must be a number of at least 1.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [ { "enemy": "fighter", "most": 1, "start": 2 } ] }""", "'fights[0].custom.kinds[0].start' must not be more than its 'most'.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [ { "enemy": "fighter", "most": 1 } ] }""", "'fights[0].custom.kinds' must 'start' with 1 to 4 ships in all, not 0.")]
    [InlineData("""{ "most": 1, "nearest": 400, "farthest": 800, "apart": 300, "kinds": [ { "enemy": "fighter", "most": 1, "start": 1 }, { "enemy": "gunship", "most": 1, "start": 1 } ] }""", "'fights[0].custom.kinds' must 'start' with 1 to 1 ships in all, not 2.")]
    [InlineData("""{ "most": 4, "nearest": 400, "farthest": 800, "apart": 3000, "kinds": [ { "enemy": "fighter", "most": 1, "start": 1 }, { "enemy": "gunship", "most": 1 } ] }""", "'fights[0].custom': seed 0 found no clear start for 1 of 'gunship' in 200 tries.")]
    public void Bad_rules_are_refused_with_their_name(string rules, string message)
    {
        var list = FightList.Parse($$"""{ "fights": [ { "id": "c", "name": "C", "custom": {{rules}} } ] }""", Arena, Catalog);

        Assert.Equal($"Fight data: {message}", list.Error);
    }

    [Fact]
    public void A_row_whose_neighbors_would_overlap_is_refused()
    {
        var list = FightList.Parse($$"""{ "fights": [ {{Custom.Replace("\"spread\": 100", "\"spread\": 1", StringComparison.Ordinal)}} ] }""", Arena, Catalog);

        Assert.StartsWith("Fight data: 'fights[0].custom.kinds[0].spread' must be a number of at least ", list.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_custom_fight_that_also_brings_drones_is_refused()
    {
        var list = FightList.Parse($$"""{ "fights": [ {{Custom.Replace("\"custom\": {", "\"drones\": true, \"custom\": {", StringComparison.Ordinal)}} ] }""", Arena, Catalog);

        Assert.Equal("Fight data: 'fights[0]' must leave out 'drones', 'enemies' and 'random': the player picks the enemies of a 'custom' fight.", list.Error);
    }

    /// <summary>Every lineup within the most of each kind and of all.</summary>
    private static List<Lineup> AllLineups(Lineup start)
    {
        IEnumerable<IReadOnlyList<LineupEntry>> picks = [[]];
        foreach (var entry in start.Entries)
        {
            picks = picks.SelectMany(pick => Enumerable.Range(0, entry.Most + 1).Select(count => (IReadOnlyList<LineupEntry>)[.. pick, entry with { Count = count }]))
                .Where(pick => pick.Sum(picked => picked.Count) <= start.Most);
        }

        return [.. picks.Select(entries => start with { Entries = entries }).Where(lineup => !lineup.IsEmpty)];
    }

    private static bool AnyOverlap(List<Enemy> enemies)
    {
        return enemies.Where((enemy, index) => enemies.Skip(index + 1).Any(other => (enemy.Position - other.Position).Length < enemy.Shape.Radius + other.Shape.Radius)).Any();
    }
}

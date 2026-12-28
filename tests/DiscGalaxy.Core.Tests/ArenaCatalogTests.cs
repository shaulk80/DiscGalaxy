using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ArenaCatalogTests
{
    private static DataFile Arena(string id, string? fileName = null, double asteroidX = 1500)
    {
        var json = $$"""
            {
              "id": "{{id}}",
              "name": "The {{id}}",
              "radius": 2000,
              "bounce": 0.2,
              "droneKnock": { "mass": 1, "recovery": 2 },
              "asteroids": [ { "x": {{asteroidX}}, "y": 0, "radius": 80 } ],
              "drones": []
            }
            """;
        return new DataFile(fileName ?? $"{id}.json", json);
    }

    [Fact]
    public void Arenas_come_in_the_order_of_their_files_names()
    {
        var catalog = ArenaCatalog.Parse([Arena("star"), Arena("field"), Arena("planet")], DebrisCatalog.Empty).Value!;

        Assert.Equal(["field", "planet", "star"], catalog.Arenas.Select(arena => arena.Id));
        Assert.Equal("field", catalog.First.Id);
        Assert.Equal("The planet", catalog.Find("planet")?.Name);
        Assert.Null(catalog.Find("nebula"));
    }

    [Fact]
    public void A_folder_without_a_file_is_refused()
    {
        Assert.Equal("Arena data: there is no arena file.", ArenaCatalog.Parse([], DebrisCatalog.Empty).Error);
    }

    [Fact]
    public void A_file_not_named_by_its_id_is_refused()
    {
        var catalog = ArenaCatalog.Parse([Arena("field"), Arena("star", "sun.json")], DebrisCatalog.Empty);

        Assert.Equal("Arena file sun.json: 'id' is 'star', so the file must be named star.json.", catalog.Error);
    }

    /// <summary>The player picks the arena, so a fight that one arena has no room for is refused, naming that arena.</summary>
    [Theory]
    [InlineData("""{ "enemy": "fighter", "x": 1000, "y": 0 }""", "'fights[0].enemies[0]' must start inside the wall and clear of the asteroids. (Arena 'star'.)")]
    [InlineData("""{ "enemy": "fighter", "x": 0, "y": 1000 }""", null)]
    public void A_fight_must_start_clear_in_every_arena(string enemy, string? error)
    {
        var arenas = ArenaCatalog.Parse([Arena("field"), Arena("star", asteroidX: 1000)], DebrisCatalog.Empty).Value!;
        var json = $$"""{ "fights": [ { "id": "duel", "name": "Duel", "enemies": [ {{enemy}} ] } ] }""";

        var fights = FightList.Parse(json, arenas, TestEnemies.Catalog);

        Assert.Equal(error is null ? null : $"Fight data: {error}", fights.Error);
    }
}

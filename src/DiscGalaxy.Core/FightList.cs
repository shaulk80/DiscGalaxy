using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The fights the session screen offers, loaded from game/data/fights.json (decision 0011). It lists them by group
/// (<see cref="Preview"/>); the first it lists is picked until the player picks another.
/// </summary>
/// <param name="Fights">The fights, at least one, each with its own id.</param>
public sealed record FightList(
    [property: JsonPropertyName("fights"), JsonRequired] IReadOnlyList<FightPlan> Fights)
{
    /// <summary>Reads the fight list; its enemies must be in the catalog and must start clear of the arena's wall and asteroids.</summary>
    public static Result<FightList> Parse(string json, ArenaLayout arena, EnemyCatalog catalog)
    {
        return TuningData.Parse<FightList>(json, "Fight data", list => list.Error(arena, catalog));
    }

    /// <summary>Reads the fight list; every fight must be able to start in every arena, since the player picks the arena. An error names the arena it was found in.</summary>
    public static Result<FightList> Parse(string json, ArenaCatalog arenas, EnemyCatalog catalog)
    {
        return TuningData.Parse<FightList>(json, "Fight data", list => arenas.Arenas.Select(arena => list.ErrorIn(arena, catalog)).FirstOrDefault(error => error is not null));
    }

    /// <summary>The fight with that id, or the first the session screen lists when the id is null or unknown.</summary>
    public FightPlan Find(string? id)
    {
        return Fights.FirstOrDefault(fight => fight.Id == id) ?? Fights.OrderBy(fight => fight.Group).First();
    }

    /// <summary>What the first random fight spends, to compare a lineup's cost with (<see cref="Lineup.Cost"/>); null without a random fight.</summary>
    [JsonIgnore]
    public double? RandomBudget => Fights.Select(fight => fight.Random?.Budget).FirstOrDefault(budget => budget is not null);

    /// <summary>The lineup the first custom fight starts a session with; null without a custom fight.</summary>
    public Lineup? StartingLineup(EnemyCatalog catalog)
    {
        return Fights.FirstOrDefault(fight => fight.Custom is not null)?.Custom?.StartingLineup(catalog);
    }

    /// <summary>
    /// The fights as the session screen lists them: by group in the order of <see cref="FightGroup"/>, each fight with
    /// what it brings; a group without fights is left out.
    /// </summary>
    public IReadOnlyList<FightGroupPreview> Preview(ArenaLayout arena, EnemyCatalog catalog)
    {
        return
        [
            .. Enum.GetValues<FightGroup>()
                .Select(group => new FightGroupPreview(group, [.. Fights.Where(fight => fight.Group == group).Select(fight => new FightPreview(fight, fight.Roster(arena, catalog)))]))
                .Where(group => group.Fights.Count > 0),
        ];
    }

    private string? ErrorIn(ArenaLayout arena, EnemyCatalog catalog)
    {
        return Error(arena, catalog) is { } error ? $"{error} (Arena '{arena.Id}'.)" : null;
    }

    private string? Error(ArenaLayout arena, EnemyCatalog catalog)
    {
        // "fights": null passes JsonRequired, so it can be null here despite its type.
        if (Fights is null || Fights.Count == 0)
        {
            return "'fights' must be a list of at least one fight.";
        }

        var error = DataChecks.Entries("fights", Fights, (fight, name) => fight.Error(name, arena, catalog));
        if (error is not null)
        {
            return error;
        }

        var repeated = Fights.GroupBy(fight => fight.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"The id '{repeated.Key}' is used by more than one fight.";
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The fights the loadout screen offers, in its order, loaded from game/data/fights.json (decision 0011). The first
/// one is picked until the player picks another.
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

    /// <summary>The fight with that id, or the first one when the id is null or unknown.</summary>
    public FightPlan Find(string? id)
    {
        return Fights.FirstOrDefault(fight => fight.Id == id) ?? Fights[0];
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

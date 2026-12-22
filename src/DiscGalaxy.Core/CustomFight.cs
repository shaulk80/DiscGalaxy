using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The rules of the custom fight, the "custom" object of a fight in game/data/fights.json (decision 0053): the player
/// picks how many of each kind come (<see cref="Lineup"/>), and a seed draws where each kind's group starts, by the same
/// rules as in a random fight (<see cref="GroupPlacer"/>).
/// </summary>
/// <param name="Most">At most how many ships of all kinds together.</param>
/// <param name="Nearest">The least distance, in pixels, from the arena center (the ship's start) to a group's middle.</param>
/// <param name="Farthest">The greatest distance from the arena center to a group's middle.</param>
/// <param name="Apart">The least distance, in pixels, between the starts of two groups.</param>
/// <param name="Kinds">The kinds on offer, each with its most and how many the session starts with.</param>
public sealed record CustomFight(
    [property: JsonPropertyName("most"), JsonRequired] int Most,
    [property: JsonPropertyName("nearest"), JsonRequired] double Nearest,
    [property: JsonPropertyName("farthest"), JsonRequired] double Farthest,
    [property: JsonPropertyName("apart"), JsonRequired] double Apart,
    [property: JsonPropertyName("kinds"), JsonRequired] IReadOnlyList<CustomKind> Kinds) : IGroupStarts
{
    /// <summary>How many seeds the data check draws, so data that leaves no room for the groups is refused when read.</summary>
    private const int CheckedSeeds = 20;

    /// <summary>The lineup a session starts with.</summary>
    public Lineup StartingLineup(EnemyCatalog catalog)
    {
        return LineupOf(kind => kind.Start, catalog);
    }

    /// <summary>The lineup's enemies at the starts the seed draws, or an error for an empty lineup or when a group found no clear start.</summary>
    public Result<IReadOnlyList<EnemyPlacement>> Draw(Lineup lineup, int seed, ArenaLayout arena, EnemyCatalog catalog)
    {
        if (lineup.IsEmpty)
        {
            return Result<IReadOnlyList<EnemyPlacement>>.Fail("has no ships in its lineup.");
        }

        var state = SplitMix.Mix((ulong)seed);
        var groups = Kinds
            .Select(kind => new EnemyGroup(kind.Enemy, lineup.CountOf(kind.Enemy), kind.Spread))
            .Where(group => group.Count > 0);
        var placed = GroupPlacer.Place(this, groups, arena, catalog, ref state);
        return placed.IsSuccess ? placed : Result<IReadOnlyList<EnemyPlacement>>.Fail($"seed {seed} {placed.Error}");
    }

    /// <param name="name">How error messages name this object, such as "fights[15].custom".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        var error = DataChecks.AtLeast($"{name}.most", Most, 1)
            ?? GroupPlacer.Error(name, this, arena)
            ?? DrawnKinds.Error($"{name}.kinds", Kinds, catalog, (kind, entry) => kind.Error(entry))
            ?? DataChecks.Entries($"{name}.kinds", Kinds, (kind, entry) => kind.SpreadError(entry, catalog));
        if (error is not null)
        {
            return error;
        }

        var start = Kinds.Sum(kind => kind.Start);
        if (start < 1 || start > Most)
        {
            return $"'{name}.kinds' must 'start' with 1 to {Most} ships in all, not {start}.";
        }

        var fullest = FullestLineup(catalog);
        var failed = Enumerable.Range(0, CheckedSeeds).Select(seed => Draw(fullest, seed, arena, catalog)).FirstOrDefault(draw => !draw.IsSuccess);
        return failed is null ? null : $"'{name}': {failed.Error}";
    }

    /// <summary>The lineup hardest to find room for: as many kinds as fit, then as many of each as fit, one of each in turn.</summary>
    private Lineup FullestLineup(EnemyCatalog catalog)
    {
        var lineup = LineupOf(_ => 0, catalog);
        while (Kinds.Any(kind => lineup.CanAdd(kind.Enemy)))
        {
            lineup = Kinds.Aggregate(lineup, (filled, kind) => filled.Add(kind.Enemy));
        }

        return lineup;
    }

    private Lineup LineupOf(Func<CustomKind, int> count, EnemyCatalog catalog)
    {
        // Parsing refused unknown ids (DrawnKinds), so every kind is found.
        return new Lineup([.. Kinds.Select(kind => (Rules: kind, Kind: catalog.Find(kind.Enemy))).Where(pair => pair.Kind is not null).Select(pair => new LineupEntry(pair.Kind!, count(pair.Rules), pair.Rules.Most))], Most);
    }
}

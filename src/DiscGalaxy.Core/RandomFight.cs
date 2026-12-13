using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The rules of a random fight, the "random" object of a fight in game/data/fights.json (decision 0024): it spends a
/// budget on enemies of the kinds it lists, each costing its "cost" from game/data/enemies.json, at most "most" of a
/// kind, and starts each kind's group at a random spot between <see cref="Nearest"/> and <see cref="Farthest"/> from
/// the ship, clear of the wall, the asteroids and the other groups. A seed decides it all (<see cref="Draw"/>).
/// </summary>
/// <param name="Budget">What the fight spends on enemies; it picks until no kind it may still add fits what is left.</param>
/// <param name="Nearest">The least distance, in pixels, from the arena center (the ship's start) to a group's middle.</param>
/// <param name="Farthest">The greatest distance from the arena center to a group's middle.</param>
/// <param name="Apart">The least distance, in pixels, between the starts of two groups.</param>
/// <param name="Spread">Pixels between neighbors in a group's row.</param>
/// <param name="Kinds">The kinds it may bring, each with its most.</param>
public sealed record RandomFight(
    [property: JsonPropertyName("budget"), JsonRequired] double Budget,
    [property: JsonPropertyName("nearest"), JsonRequired] double Nearest,
    [property: JsonPropertyName("farthest"), JsonRequired] double Farthest,
    [property: JsonPropertyName("apart"), JsonRequired] double Apart,
    [property: JsonPropertyName("spread"), JsonRequired] double Spread,
    [property: JsonPropertyName("kinds"), JsonRequired] IReadOnlyList<RandomKind> Kinds)
{
    /// <summary>How many seeds the data check draws, so data that leaves no room for the groups is refused when read.</summary>
    private const int CheckedSeeds = 20;

    /// <summary>The enemies the seed brings and where they start, or an error when a group found no clear start.</summary>
    public Result<IReadOnlyList<EnemyPlacement>> Draw(int seed, ArenaLayout arena, EnemyCatalog catalog)
    {
        return RandomDraw.Enemies(this, seed, arena, catalog);
    }

    /// <param name="name">How error messages name this object, such as "fights[8].random".</param>
    internal string? Error(string name, ArenaLayout arena, EnemyCatalog catalog)
    {
        var error = DataChecks.Positive($"{name}.budget", Budget)
            ?? DataChecks.Positive($"{name}.nearest", Nearest)
            ?? DataChecks.AtLeast($"{name}.farthest", Farthest, Nearest)
            ?? (Farthest < arena.Radius ? null : $"'{name}.farthest' must be less than the arena's radius.")
            ?? DataChecks.NonNegative($"{name}.apart", Apart)
            ?? DataChecks.Positive($"{name}.spread", Spread)
            ?? KindsError(name, catalog);
        if (error is not null)
        {
            return error;
        }

        var failed = Enumerable.Range(0, CheckedSeeds).Select(seed => Draw(seed, arena, catalog)).FirstOrDefault(draw => !draw.IsSuccess);
        return failed is null ? null : $"'{name}': {failed.Error}";
    }

    private string? KindsError(string name, EnemyCatalog catalog)
    {
        // "kinds": null passes JsonRequired, so it can be null here despite its type.
        if (Kinds is null || Kinds.Count == 0)
        {
            return $"'{name}.kinds' must be a list of at least one kind.";
        }

        var error = DataChecks.Entries($"{name}.kinds", Kinds, (kind, entry) => kind.Error(entry, catalog));
        if (error is not null)
        {
            return error;
        }

        var repeated = Kinds.GroupBy(kind => kind.Enemy).FirstOrDefault(group => group.Count() > 1);
        if (repeated is not null)
        {
            return $"'{name}.kinds' lists '{repeated.Key}' more than once.";
        }

        var cheapest = Kinds.Min(kind => catalog.Find(kind.Enemy)?.Cost ?? double.PositiveInfinity);
        return cheapest <= Budget ? null : $"'{name}.budget' must pay for at least one enemy of its kinds.";
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A kind of enemy a random fight may bring, an entry of the "kinds" list of a fight's "random" object in
/// game/data/fights.json (<see cref="RandomFight"/>): which kind, at most how many, and how many always come together.
/// The kind needs a cost in game/data/enemies.
/// </summary>
/// <param name="Enemy">The id of its kind in game/data/enemies.</param>
/// <param name="Most">At most how many of them one random fight brings.</param>
/// <param name="Pack">How many of them are drawn and paid for at once, such as 2 for a pair that is nothing without its mate; left out, 1.</param>
public sealed record RandomKind(
    [property: JsonPropertyName("enemy"), JsonRequired] string Enemy,
    [property: JsonPropertyName("most"), JsonRequired] int Most,
    [property: JsonPropertyName("pack")] int Pack = 1)
{
    /// <summary>What one pack takes from the budget; a kind that is unknown or has no cost (refused by the data checks) can never be paid for.</summary>
    internal double PackCost(EnemyCatalog catalog)
    {
        return catalog.Find(Enemy)?.Cost * Pack ?? double.PositiveInfinity;
    }

    /// <param name="name">How error messages name this entry, such as "fights[8].random.kinds[0]".</param>
    internal string? Error(string name, EnemyCatalog catalog)
    {
        var error = DataChecks.Text($"{name}.enemy", Enemy)
            ?? DataChecks.AtLeast($"{name}.pack", Pack, 1)
            ?? DataChecks.AtLeast($"{name}.most", Most, Pack);
        if (error is not null)
        {
            return error;
        }

        if (catalog.Find(Enemy) is not { } kind)
        {
            return $"'{name}.enemy' names '{Enemy}', which enemy data does not have.";
        }

        return kind.Cost is null ? $"'{name}.enemy' names '{Enemy}', which has no 'cost' in enemy data." : null;
    }
}

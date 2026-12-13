using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A kind of enemy a random fight may bring, an entry of the "kinds" list of a fight's "random" object in
/// game/data/fights.json (<see cref="RandomFight"/>): which kind and at most how many. The kind needs a cost in
/// game/data/enemies.json.
/// </summary>
/// <param name="Enemy">The id of its kind in game/data/enemies.json.</param>
/// <param name="Most">At most how many of them one random fight brings.</param>
public sealed record RandomKind(
    [property: JsonPropertyName("enemy"), JsonRequired] string Enemy,
    [property: JsonPropertyName("most"), JsonRequired] int Most)
{
    /// <param name="name">How error messages name this entry, such as "fights[8].random.kinds[0]".</param>
    internal string? Error(string name, EnemyCatalog catalog)
    {
        var error = DataChecks.Text($"{name}.enemy", Enemy) ?? DataChecks.AtLeast($"{name}.most", Most, 1);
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

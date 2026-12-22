using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A kind of enemy the player may put in the custom fight, an entry of the "kinds" list of a fight's "custom" object in
/// game/data/fights.json (<see cref="CustomFight"/>). The kind needs a cost in game/data/enemies.
/// </summary>
/// <param name="Enemy">The id of its kind in game/data/enemies.</param>
/// <param name="Most">At most how many of them the player may pick.</param>
/// <param name="Start">How many are picked when a session starts; left out, none.</param>
/// <param name="Spread">Pixels between neighbors in their row, at least the width of the circle around the hull; needed when there may be more than one.</param>
public sealed record CustomKind(
    [property: JsonPropertyName("enemy"), JsonRequired] string Enemy,
    [property: JsonPropertyName("most"), JsonRequired] int Most,
    [property: JsonPropertyName("start")] int Start = 0,
    [property: JsonPropertyName("spread")] double Spread = 0) : IDrawnKind
{
    /// <param name="name">How error messages name this entry, such as "fights[15].custom.kinds[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.enemy", Enemy)
            ?? DataChecks.AtLeast($"{name}.most", Most, 1)
            ?? DataChecks.AtLeast($"{name}.start", Start, 0)
            ?? (Start <= Most ? null : $"'{name}.start' must not be more than its 'most'.");
    }

    /// <summary>Neighbors in the row may not start with the circles around their hulls overlapping.</summary>
    internal string? SpreadError(string name, EnemyCatalog catalog)
    {
        var width = 2 * (catalog.Find(Enemy)?.HullShape.Reach ?? 0);
        return Most > 1 ? DataChecks.AtLeast($"{name}.spread", Spread, Math.Ceiling(width)) : null;
    }
}

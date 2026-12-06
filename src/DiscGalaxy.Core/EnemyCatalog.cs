using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Every kind of enemy the game knows, loaded from game/data/enemies.json (decision 0011). The fights name them by
/// id (<see cref="EnemyPlacement.Enemy"/>).
/// </summary>
/// <param name="Enemies">The kinds, at least one, each with its own id.</param>
public sealed record EnemyCatalog(
    [property: JsonPropertyName("enemies"), JsonRequired] IReadOnlyList<EnemyKind> Enemies)
{
    public static Result<EnemyCatalog> Parse(string json)
    {
        return TuningData.Parse<EnemyCatalog>(json, "Enemy data", catalog => catalog.Error());
    }

    /// <summary>The kind with that id, or null.</summary>
    public EnemyKind? Find(string id)
    {
        return Enemies.FirstOrDefault(kind => kind.Id == id);
    }

    private string? Error()
    {
        // "enemies": null passes JsonRequired, so it can be null here despite its type.
        if (Enemies is null || Enemies.Count == 0)
        {
            return "'enemies' must be a list of at least one enemy.";
        }

        var error = DataChecks.Entries("enemies", Enemies, (kind, name) => kind.Error(name));
        if (error is not null)
        {
            return error;
        }

        var repeated = Enemies.GroupBy(kind => kind.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"The id '{repeated.Key}' is used by more than one enemy.";
    }
}

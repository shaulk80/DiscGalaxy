using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Every kind of enemy the game knows, loaded from game/data/enemies.json (decision 0011). The fights name them by
/// id (<see cref="EnemyPlacement.Enemy"/>). As read, each kind has its values at Easy; <see cref="At"/> gives a fight its
/// difficulty level.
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

    /// <summary>The same kinds in the same order with their values at the difficulty level (<see cref="EnemyLevels"/>); parsing checked every level.</summary>
    public Result<EnemyCatalog> At(Difficulty difficulty)
    {
        var kinds = Enemies.Select((kind, index) => EnemyLevels.At(kind, difficulty, $"enemies[{index}]")).ToList();
        var failed = kinds.FirstOrDefault(kind => !kind.IsSuccess);
        return failed is null
            ? Result<EnemyCatalog>.Ok(new EnemyCatalog([.. kinds.Select(kind => kind.Value!)]))
            : Result<EnemyCatalog>.Fail($"Enemy data: {failed.Error}");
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
        return repeated is null ? PatientsError() : $"The id '{repeated.Key}' is used by more than one enemy.";
    }

    /// <summary>Every kind a mender names (<see cref="MendPart.Kinds"/>) must be in the catalog and have a "repair" object, or there is nothing to restore.</summary>
    private string? PatientsError()
    {
        var patients = Enemies.SelectMany(kind => kind.Phases.SelectMany(phase => phase.Mend?.Kinds ?? []).Select(patient => new { Mender = kind.Id, Patient = patient }));
        var wrong = patients.FirstOrDefault(entry => Find(entry.Patient)?.Repair is null);
        return wrong is null ? null : $"'{wrong.Mender}' mends '{wrong.Patient}', which is not an enemy with a 'repair' object.";
    }
}

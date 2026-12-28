namespace DiscGalaxy.Core;

/// <summary>
/// Every kind of enemy the game knows, loaded from game/data/enemies, one file per kind named by its id (decisions 0011
/// and 0050). The fights name them by id (<see cref="EnemyPlacement.Enemy"/>). As read, each kind has its values at Easy;
/// <see cref="At"/> gives a fight its difficulty level.
/// </summary>
/// <param name="Enemies">The kinds, at least one, each with its own id; as read, in the order of their files' names.</param>
public sealed record EnemyCatalog(IReadOnlyList<EnemyKind> Enemies)
{
    /// <summary>What a file holds, as the error messages name it.</summary>
    private const string FileKind = "Enemy";

    /// <param name="files">Every file of the folder, in any order.</param>
    public static Result<EnemyCatalog> Parse(IReadOnlyList<DataFile> files)
    {
        var catalog = FromKinds(DataFolder.Parse<EnemyKind>(files, FileKind, kind => kind.Error(""), kind => kind.Id));
        return catalog.Value?.PatientsError() is { } error ? Result<EnemyCatalog>.Fail(error) : catalog;
    }

    /// <summary>The kind with that id, or null.</summary>
    public EnemyKind? Find(string id)
    {
        return Enemies.FirstOrDefault(kind => kind.Id == id);
    }

    /// <summary>The same kinds in the same order with their values at the difficulty level (<see cref="EnemyLevels"/>); parsing checked every level.</summary>
    public Result<EnemyCatalog> At(Difficulty difficulty)
    {
        return FromKinds(DataFolder.All(Enemies.Select(kind => AtLevel(kind, difficulty))));
    }

    private static Result<EnemyKind> AtLevel(EnemyKind kind, Difficulty difficulty)
    {
        var leveled = EnemyLevels.At(kind, difficulty);
        return leveled.IsSuccess ? leveled : Result<EnemyKind>.Fail($"{DataFolder.SourceOf(FileKind, kind.Id)}: {leveled.Error}");
    }

    private static Result<EnemyCatalog> FromKinds(Result<IReadOnlyList<EnemyKind>> kinds)
    {
        return kinds.Value is null
            ? Result<EnemyCatalog>.Fail(kinds.Error ?? "Enemy data did not load.")
            : Result<EnemyCatalog>.Ok(new EnemyCatalog(kinds.Value));
    }

    /// <summary>Every kind a mender names (<see cref="MendPart.Kinds"/>) must be in the catalog and have a "repair" object, or there is nothing to restore.</summary>
    private string? PatientsError()
    {
        var patients = Enemies.SelectMany(kind => kind.Phases.SelectMany(phase => phase.Mend?.Kinds ?? []).Select(patient => new { Mender = kind.Id, Patient = patient }));
        var wrong = patients.FirstOrDefault(entry => Find(entry.Patient)?.Repair is null);
        return wrong is null ? null : $"{DataFolder.SourceOf(FileKind, wrong.Mender)}: it mends '{wrong.Patient}', which is not an enemy with a 'repair' object.";
    }
}

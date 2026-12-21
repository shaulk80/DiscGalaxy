namespace DiscGalaxy.Core;

/// <summary>
/// Every kind of enemy the game knows, loaded from game/data/enemies, one file per kind named by its id (decisions 0011
/// and 0050). The fights name them by id (<see cref="EnemyPlacement.Enemy"/>). As read, each kind has its values at Easy;
/// <see cref="At"/> gives a fight its difficulty level.
/// </summary>
/// <param name="Enemies">The kinds, at least one, each with its own id; as read, in the order of their files' names.</param>
public sealed record EnemyCatalog(IReadOnlyList<EnemyKind> Enemies)
{
    /// <param name="files">Every file of the folder, in any order: a folder lists its files in no fixed order, so the kinds are sorted here.</param>
    public static Result<EnemyCatalog> Parse(IReadOnlyList<DataFile> files)
    {
        if (files.Count == 0)
        {
            return Result<EnemyCatalog>.Fail("Enemy data: there is no enemy file.");
        }

        var kinds = files.OrderBy(file => file.Name, StringComparer.Ordinal).Select(ParseFile).ToList();
        var catalog = FromKinds(kinds);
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
        return FromKinds([.. Enemies.Select(kind => AtLevel(kind, difficulty))]);
    }

    private static Result<EnemyKind> ParseFile(DataFile file)
    {
        return TuningData.Parse<EnemyKind>(file.Text, Source(file.Name), kind => kind.Error("") ?? FileNameError(kind, file.Name));
    }

    private static Result<EnemyKind> AtLevel(EnemyKind kind, Difficulty difficulty)
    {
        var leveled = EnemyLevels.At(kind, difficulty);
        return leveled.IsSuccess ? leveled : Result<EnemyKind>.Fail($"{Source(FileName(kind.Id))}: {leveled.Error}");
    }

    /// <summary>The catalog of the kinds; the first one that failed fails it.</summary>
    private static Result<EnemyCatalog> FromKinds(IReadOnlyList<Result<EnemyKind>> kinds)
    {
        var failed = kinds.FirstOrDefault(kind => !kind.IsSuccess);
        return failed is null
            ? Result<EnemyCatalog>.Ok(new EnemyCatalog([.. kinds.Select(kind => kind.Value!)]))
            : Result<EnemyCatalog>.Fail(failed.Error ?? "Enemy data did not load.");
    }

    /// <summary>A file is named by its enemy's id, so an enemy is found by its file and no two can share an id.</summary>
    private static string? FileNameError(EnemyKind kind, string fileName)
    {
        return fileName == FileName(kind.Id) ? null : $"'id' is '{kind.Id}', so the file must be named {FileName(kind.Id)}.";
    }

    /// <summary>Every kind a mender names (<see cref="MendPart.Kinds"/>) must be in the catalog and have a "repair" object, or there is nothing to restore.</summary>
    private string? PatientsError()
    {
        var patients = Enemies.SelectMany(kind => kind.Phases.SelectMany(phase => phase.Mend?.Kinds ?? []).Select(patient => new { Mender = kind.Id, Patient = patient }));
        var wrong = patients.FirstOrDefault(entry => Find(entry.Patient)?.Repair is null);
        return wrong is null ? null : $"{Source(FileName(wrong.Mender))}: it mends '{wrong.Patient}', which is not an enemy with a 'repair' object.";
    }

    private static string FileName(string id)
    {
        return $"{id}.json";
    }

    /// <summary>How error messages name a file, such as "Enemy file pirate.json".</summary>
    private static string Source(string fileName)
    {
        return $"Enemy file {fileName}";
    }
}

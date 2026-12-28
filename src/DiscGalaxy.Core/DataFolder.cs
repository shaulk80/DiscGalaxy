namespace DiscGalaxy.Core;

/// <summary>
/// Reads a data folder that holds a file per thing, each named by the thing's id (decisions 0050 and 0067), such as
/// game/data/enemies. Errors name the file, for example "Enemy file pirate.json: 'cost' must be a positive number."
/// </summary>
internal static class DataFolder
{
    /// <param name="files">Every file of the folder, in any order: a folder lists its files in no fixed order, so they are sorted by name here.</param>
    /// <param name="kind">What a file holds, as the error messages name it, such as "Enemy".</param>
    /// <param name="error">The record's range checks: an error message, or null when the values are usable.</param>
    /// <param name="id">The id of a record that passed them.</param>
    /// <returns>The files' records in the order of the files' names, at least one; or the error of the first file that failed.</returns>
    public static Result<IReadOnlyList<T>> Parse<T>(IReadOnlyList<DataFile> files, string kind, Func<T, string?> error, Func<T, string> id)
        where T : class
    {
        if (files.Count == 0)
        {
            return Result<IReadOnlyList<T>>.Fail($"{kind} data: there is no {kind.ToLowerInvariant()} file.");
        }

        return All(files
            .OrderBy(file => file.Name, StringComparer.Ordinal)
            .Select(file => TuningData.Parse<T>(file.Text, Source(kind, file.Name), data => error(data) ?? FileNameError(id(data), file.Name))));
    }

    /// <summary>The values of all the results, in their order; the first one that failed fails it.</summary>
    public static Result<IReadOnlyList<T>> All<T>(IEnumerable<Result<T>> results)
        where T : class
    {
        var values = new List<T>();
        foreach (var result in results)
        {
            if (result.Value is null)
            {
                return Result<IReadOnlyList<T>>.Fail(result.Error ?? "The data did not load.");
            }

            values.Add(result.Value);
        }

        return Result<IReadOnlyList<T>>.Ok(values);
    }

    /// <summary>How error messages name the file of an id, such as "Enemy file pirate.json".</summary>
    public static string SourceOf(string kind, string id)
    {
        return Source(kind, FileName(id));
    }

    private static string Source(string kind, string fileName)
    {
        return $"{kind} file {fileName}";
    }

    private static string FileName(string id)
    {
        return $"{id}.json";
    }

    /// <summary>A file is named by its id, so a thing is found by its file and no two can share an id.</summary>
    private static string? FileNameError(string id, string fileName)
    {
        return fileName == FileName(id) ? null : $"'id' is '{id}', so the file must be named {FileName(id)}.";
    }
}

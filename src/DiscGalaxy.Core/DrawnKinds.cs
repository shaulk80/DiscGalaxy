namespace DiscGalaxy.Core;

/// <summary>The data checks shared by the "kinds" lists of the random and the custom fight.</summary>
internal static class DrawnKinds
{
    /// <summary>The list must hold at least one kind, each once, and each must be in the enemy data with a cost.</summary>
    /// <param name="name">How error messages name the list, such as "fights[8].random.kinds".</param>
    /// <param name="kinds">The list; "kinds": null passes JsonRequired, so it can be null despite its type.</param>
    /// <param name="valuesError">Checks an entry's own values before its kind is looked up.</param>
    public static string? Error<T>(string name, IReadOnlyList<T>? kinds, EnemyCatalog catalog, Func<T, string, string?> valuesError)
        where T : class, IDrawnKind
    {
        if (kinds is null || kinds.Count == 0)
        {
            return $"'{name}' must be a list of at least one kind.";
        }

        var error = DataChecks.Entries(name, kinds, (kind, entry) => valuesError(kind, entry) ?? CostError(entry, kind.Enemy, catalog));
        if (error is not null)
        {
            return error;
        }

        var repeated = kinds.GroupBy(kind => kind.Enemy).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"'{name}' lists '{repeated.Key}' more than once.";
    }

    private static string? CostError(string name, string enemy, EnemyCatalog catalog)
    {
        if (catalog.Find(enemy) is not { } kind)
        {
            return $"'{name}.enemy' names '{enemy}', which enemy data does not have.";
        }

        return kind.Cost is null ? $"'{name}.enemy' names '{enemy}', which has no 'cost' in enemy data." : null;
    }
}

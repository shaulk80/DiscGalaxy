using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>Every kind of debris an arena can hold, loaded from game/data/debris.json (decision 0068).</summary>
/// <param name="Kinds">The kinds, each with its own id.</param>
public sealed record DebrisCatalog(
    [property: JsonPropertyName("kinds"), JsonRequired] IReadOnlyList<DebrisKind> Kinds)
{
    /// <summary>No kinds: for arenas without debris.</summary>
    public static DebrisCatalog Empty { get; } = new([]);

    public static Result<DebrisCatalog> Parse(string json)
    {
        return TuningData.Parse<DebrisCatalog>(json, "Debris data", catalog => catalog.Error());
    }

    /// <summary>The kind with that id, or null.</summary>
    public DebrisKind? Find(string id)
    {
        return Kinds.FirstOrDefault(kind => kind.Id == id);
    }

    private string? Error()
    {
        // "kinds": null passes JsonRequired, so it can be null here despite its type.
        if (Kinds is null)
        {
            return "'kinds' must be a list.";
        }

        var error = DataChecks.Entries("kinds", Kinds, (kind, name) => kind.Error() is { } problem ? $"{name}: {problem}" : null);
        if (error is not null)
        {
            return error;
        }

        var repeated = Kinds.GroupBy(kind => kind.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"The id '{repeated.Key}' is used by more than one kind.";
    }
}

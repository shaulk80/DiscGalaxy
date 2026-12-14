using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Every hull the player can fly, loaded from game/data/hulls.json (decisions 0004 and 0029). The first is the one a
/// session starts with.
/// </summary>
/// <param name="Hulls">The hulls, at least one, each with its own id.</param>
public sealed record HullCatalog(
    [property: JsonPropertyName("hulls"), JsonRequired] IReadOnlyList<ShipParameters> Hulls)
{
    /// <summary>The hull a session starts with.</summary>
    [JsonIgnore]
    public ShipParameters First => Hulls[0];

    public static Result<HullCatalog> Parse(string json)
    {
        return TuningData.Parse<HullCatalog>(json, "Hull data", catalog => catalog.Error());
    }

    /// <summary>The hull with that id, or null.</summary>
    public ShipParameters? Find(string id)
    {
        return Hulls.FirstOrDefault(hull => hull.Id == id);
    }

    private string? Error()
    {
        // "hulls": null passes JsonRequired, so it can be null here despite its type.
        if (Hulls is null || Hulls.Count == 0)
        {
            return "'hulls' must be a list of at least one hull.";
        }

        var error = DataChecks.Entries("hulls", Hulls, (hull, name) => hull.Error() is { } problem ? $"{name}: {problem}" : null);
        if (error is not null)
        {
            return error;
        }

        var repeated = Hulls.GroupBy(hull => hull.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"The id '{repeated.Key}' is used by more than one hull.";
    }
}

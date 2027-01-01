using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The look of an arena's planet, from game/data/art/planet.json (decisions 0049, 0070 and 0073).</summary>
/// <param name="Tint">What the colors of its surface are multiplied by, red, green and blue.</param>
/// <param name="Haze">The color of the haze around it.</param>
/// <param name="HazeWidth">Pixels from its surface out to where the haze ends; it is far narrower than the pull.</param>
/// <param name="HazeStrength">The haze's opacity at the surface, 0 to 1.</param>
/// <param name="Surfaces">What the planet can look like, at least one; the game draws one for each fight.</param>
public sealed record PlanetLook(
    [property: JsonPropertyName("tint"), JsonRequired] IReadOnlyList<double> Tint,
    [property: JsonPropertyName("haze"), JsonRequired] IReadOnlyList<double> Haze,
    [property: JsonPropertyName("hazeWidth"), JsonRequired] double HazeWidth,
    [property: JsonPropertyName("hazeStrength"), JsonRequired] double HazeStrength,
    [property: JsonPropertyName("surfaces"), JsonRequired] IReadOnlyList<PlanetSurface> Surfaces)
{
    /// <summary>The surface with that number; past the last one it starts over, so a number drawn before a reload of the data stays good.</summary>
    public PlanetSurface SurfaceAt(int number)
    {
        return Surfaces[number % Surfaces.Count];
    }

    internal string? Error()
    {
        return DataChecks.Color("tint", Tint)
            ?? DataChecks.Color("haze", Haze)
            ?? DataChecks.Positive("hazeWidth", HazeWidth)
            ?? DataChecks.Fraction("hazeStrength", HazeStrength)
            ?? SurfacesError();
    }

    private string? SurfacesError()
    {
        // "surfaces": null passes JsonRequired, so it can be null here despite its type.
        if (Surfaces is null || Surfaces.Count == 0)
        {
            return "'surfaces' must be a list of at least one surface.";
        }

        return DataChecks.Entries("surfaces", Surfaces, (surface, name) => surface.Error(name));
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>One of the surfaces a planet can have (<see cref="PlanetLook.Surfaces"/>, decision 0073).</summary>
/// <param name="Sprite">The id of its picture in game/art.</param>
/// <param name="Dust">The color of the dust that an impact throws up there.</param>
public sealed record PlanetSurface(
    [property: JsonPropertyName("sprite"), JsonRequired] string Sprite,
    [property: JsonPropertyName("dust"), JsonRequired] IReadOnlyList<double> Dust)
{
    /// <param name="name">How error messages name this object, such as "surfaces[2]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.sprite", Sprite)
            ?? DataChecks.Color($"{name}.dust", Dust);
    }
}

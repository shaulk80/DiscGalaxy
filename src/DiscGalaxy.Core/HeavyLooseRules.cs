using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The heavy ones among an arena's loose debris (<see cref="LooseRules.Heavy"/>, decision 0069): larger than the light pieces,
/// they nearly stop a ship and drift off slowly. Enemies take them for obstacles, where they lie now.
/// </summary>
/// <param name="Radius">Pieces up to this radius are loose, larger ones are fixed (<see cref="DebrisPiece.Around"/>).</param>
/// <param name="Mass">Mass of a piece of that radius as a share of the balanced hull's; a smaller one weighs less by the square of its radius.</param>
public sealed record HeavyLooseRules(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("mass"), JsonRequired] double Mass)
{
    /// <param name="lightRadius">The radius up to which pieces are light; the heavy ones are larger.</param>
    internal string? Error(double lightRadius)
    {
        return DataChecks.Positive("loose.heavy.radius", Radius)
            ?? DataChecks.Positive("loose.heavy.mass", Mass)
            ?? (Radius > lightRadius ? null : "'loose.heavy.radius' must be more than 'loose.radius'.");
    }
}

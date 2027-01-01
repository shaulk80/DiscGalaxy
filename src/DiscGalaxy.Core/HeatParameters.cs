using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The heat around a star, the "heat" object of a star in an arena file (<see cref="Star"/>). It burns in pulses, for everything in
/// it at the same moments, harder the nearer to the surface. At its rim it starts at once with <see cref="Rim"/>, so no
/// ship can stay in its outer part for free, where enemies do not follow.
/// </summary>
/// <param name="Reach">Pixels from the surface out to the rim of the heat.</param>
/// <param name="Interval">Seconds between two pulses.</param>
/// <param name="Rim">Damage of a pulse just inside the rim.</param>
/// <param name="Surface">Damage of a pulse at the surface; it grows evenly on the way there.</param>
public sealed record HeatParameters(
    [property: JsonPropertyName("reach"), JsonRequired] double Reach,
    [property: JsonPropertyName("interval"), JsonRequired] double Interval,
    [property: JsonPropertyName("rim"), JsonRequired] double Rim,
    [property: JsonPropertyName("surface"), JsonRequired] double Surface)
{
    /// <summary>Damage of a pulse to a ship whose middle is that far above the surface; 0 from the rim on.</summary>
    public double DamageAt(double height)
    {
        if (height >= Reach)
        {
            return 0;
        }

        var depth = 1 - (Math.Max(0, height) / Reach);
        return Rim + ((Surface - Rim) * depth);
    }

    /// <summary>True when a pulse falls into the step between the two times of the fight.</summary>
    public bool Pulses(double before, double after)
    {
        return Math.Floor(after / Interval) > Math.Floor(before / Interval);
    }

    /// <param name="name">How error messages name this object, such as "star.heat".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reach", Reach)
            ?? DataChecks.Positive($"{name}.interval", Interval)
            ?? DataChecks.NonNegative($"{name}.rim", Rim)
            ?? DataChecks.Positive($"{name}.surface", Surface)
            ?? DataChecks.AtLeast($"{name}.surface", Surface, Rim);
    }
}

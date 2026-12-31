using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>What flying into a planet does to a ship: the "impact" object of a planet in an arena file (<see cref="Planet"/>).</summary>
/// <param name="FreeSpeed">Speed into the surface that does no damage yet; speed along the surface never does.</param>
/// <param name="DamagePerSpeed">Damage per px/s above that.</param>
public sealed record ImpactParameters(
    [property: JsonPropertyName("freeSpeed"), JsonRequired] double FreeSpeed,
    [property: JsonPropertyName("damagePerSpeed"), JsonRequired] double DamagePerSpeed)
{
    /// <param name="speed">Speed straight into the surface; negative away from it.</param>
    public double DamageAt(double speed)
    {
        return Math.Max(0, speed - FreeSpeed) * DamagePerSpeed;
    }

    /// <param name="name">How error messages name this object, such as "planet.impact".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.freeSpeed", FreeSpeed)
            ?? DataChecks.Positive($"{name}.damagePerSpeed", DamagePerSpeed);
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a thrower's branch meets the ship's shots, the "mirror" object of a "thrower" in game/data/enemies (decision 0058):
/// it sends rounds back like a slightly curved mirror that faces them, and stops everything else (<see cref="BranchScreen"/>).
/// </summary>
/// <param name="RimAngle">Radians off the way it came that a round leaves when it meets the rim; at the middle 0, evenly more between them.</param>
/// <param name="RoundSeconds">Seconds a round flies on after it was sent back, if it meets nothing.</param>
public sealed record MirrorParameters(
    [property: JsonPropertyName("rimAngle"), JsonRequired] double RimAngle,
    [property: JsonPropertyName("roundSeconds"), JsonRequired] double RoundSeconds)
{
    /// <summary>The direction in which a round leaves the branch.</summary>
    /// <param name="direction">Unit vector the round flew along.</param>
    /// <param name="offset">How far beside the middle its line passes, as a share of the radius: 0 the middle, 1 the rim to the right of its flight (+Y for a flight along +X), -1 the rim to the left.</param>
    public Vec2 Reflected(Vec2 direction, double offset)
    {
        return (direction * -1).Rotated(-RimAngle * Math.Clamp(offset, -1, 1));
    }

    /// <param name="name">How error messages name this object, such as "thrower.mirror".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.rimAngle", RimAngle)
            ?? (RimAngle < Math.PI / 2 ? null : $"'{name}.rimAngle' must be less than half of pi.")
            ?? DataChecks.Positive($"{name}.roundSeconds", RoundSeconds);
    }
}

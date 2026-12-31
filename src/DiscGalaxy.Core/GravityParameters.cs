using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>How a body of the arena pulls ships toward it: the "gravity" object of a planet in an arena file (<see cref="Planet"/>).</summary>
/// <param name="Surface">Speed gained per second toward the body at its surface, where it pulls hardest.</param>
/// <param name="Reach">Pixels from the surface out to where the pull ends; it fades evenly on the way.</param>
/// <param name="FallDrag">
/// With flight assist on, the fraction of the falling speed lost per second, as an exponential decay: whichever way the nose
/// points, the ship falls at most at the pull divided by this.
/// </param>
/// <param name="BoostFade">How much of the speed above its limit that a dive gave a ship fades per second once it no longer dives.</param>
public sealed record GravityParameters(
    [property: JsonPropertyName("surface"), JsonRequired] double Surface,
    [property: JsonPropertyName("reach"), JsonRequired] double Reach,
    [property: JsonPropertyName("fallDrag"), JsonRequired] double FallDrag,
    [property: JsonPropertyName("boostFade"), JsonRequired] double BoostFade)
{
    /// <summary>The pull at the point, toward the body's middle; it accelerates nothing beyond the reach and in the very middle.</summary>
    public Pull PullAt(Vec2 point, Circle body)
    {
        var inward = body.Center - point;
        var distance = inward.Length;
        var share = 1 - (Math.Max(0, distance - body.Radius) / Reach);
        var acceleration = share > 0 && distance > 0 ? inward * (Surface * share / distance) : Vec2.Zero;
        return new Pull(acceleration, FallDrag, BoostFade);
    }

    /// <param name="name">How error messages name this object, such as "planet.gravity".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.surface", Surface)
            ?? DataChecks.Positive($"{name}.reach", Reach)
            ?? DataChecks.NonNegative($"{name}.fallDrag", FallDrag)
            ?? DataChecks.Positive($"{name}.boostFade", BoostFade);
    }
}

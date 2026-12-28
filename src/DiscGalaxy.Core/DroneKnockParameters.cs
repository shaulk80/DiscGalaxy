using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How practice drones take a bump from the ship (<see cref="TargetCollisions"/>): the "droneKnock" object of
/// an arena file (game/data/arenas). The bounce is the arena's <see cref="ArenaLayout.Bounce"/>, as for asteroids.
/// </summary>
/// <param name="Mass">A drone's mass as a share of the ship's: 1 splits a bump evenly, more moves the ship more.</param>
/// <param name="Recovery">
/// Per second: how fast a knocked drone settles back onto its lane, without overshooting. At 2 it is about
/// back in 2 to 3 seconds.
/// </param>
public sealed record DroneKnockParameters(
    [property: JsonPropertyName("mass"), JsonRequired] double Mass,
    [property: JsonPropertyName("recovery"), JsonRequired] double Recovery)
{
    /// <summary>The share of an overlap, and of a bump's impulse, that moves the ship; the drone takes the rest.</summary>
    [JsonIgnore]
    public double ShipShare => ShipShareOf(Mass);

    /// <summary>The ship's share of a bump with a body of that mass (as a share of the ship's).</summary>
    public static double ShipShareOf(double mass)
    {
        return mass / (1 + mass);
    }

    internal string? Error()
    {
        return DataChecks.Positive("droneKnock.mass", Mass)
            ?? DataChecks.Positive("droneKnock.recovery", Recovery);
    }
}

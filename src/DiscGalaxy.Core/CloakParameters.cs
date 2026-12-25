using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A cloak, the "cloak" object of an enemy in game/data/enemies (the Skarn stalker, decision 0059). Any enemy can have one,
/// whatever its phases. While it is on, only a faint shimmer shows where the enemy is, missiles do not lock on it and the
/// tactical pause does not mark it; whatever hits it hits it as before (<see cref="CloakState"/>). It comes on whenever it
/// has recovered and the enemy's phase lets it (<see cref="IPhasePart.MayCloak"/>), and goes off when its time is up, when
/// the enemy starts to warn of an attack, so none comes from a cloaked ship, or when a hit takes hull points.
/// </summary>
/// <param name="Seconds">The longest it stays on.</param>
/// <param name="Recover">Seconds after it went off before it can come on again.</param>
/// <param name="Settle">Seconds after it came on, while the enemy fades from sight, in which a hit does not break it: rounds already in flight then are no answer to it. Below <paramref name="Seconds"/>.</param>
/// <param name="Speed">The enemy's top speed under full thrust while it is on, at least its own; speed above its own fades as fast as it brakes once the cloak is off. Left out, its own.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound of it coming on; left out, it is silent.</param>
/// <param name="OffSound">The id of the sound of it going off; left out, it is silent.</param>
/// <param name="Evade">How the enemy also uses it to get away from missiles and hits; left out, it does not, and a missile that locked before follows it into the cloak.</param>
public sealed record CloakParameters(
    [property: JsonPropertyName("seconds"), JsonRequired] double Seconds,
    [property: JsonPropertyName("recover"), JsonRequired] double Recover,
    [property: JsonPropertyName("settle")] double Settle = 0,
    [property: JsonPropertyName("speed")] double? Speed = null,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("offSound")] string? OffSound = null,
    [property: JsonPropertyName("evade")] EvadeParameters? Evade = null)
{
    /// <summary>The enemy's engines with the cloak's speed as their afterburner (<see cref="ShipMotion"/>), which burns while it is cloaked and thrusts; the same engines for a cloak without one.</summary>
    internal FlightParameters Boosted(FlightParameters flight)
    {
        return Speed is { } speed
            ? flight with { Afterburner = new AfterburnerParameters(flight.Acceleration, speed, 0, flight.BrakeDeceleration) }
            : flight;
    }

    /// <param name="name">How error messages name this object, such as "cloak".</param>
    /// <param name="maxSpeed">The enemy's own top speed.</param>
    internal string? Error(string name, double maxSpeed)
    {
        return DataChecks.Positive($"{name}.seconds", Seconds)
            ?? DataChecks.Positive($"{name}.recover", Recover)
            ?? DataChecks.NonNegative($"{name}.settle", Settle)
            ?? (Settle < Seconds ? null : $"'{name}.settle' must be below 'seconds'.")
            ?? (Speed is { } speed ? DataChecks.AtLeast($"{name}.speed", speed, maxSpeed) : null)
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (OffSound is null ? null : DataChecks.Text($"{name}.offSound", OffSound))
            ?? Evade?.Error($"{name}.evade");
    }
}

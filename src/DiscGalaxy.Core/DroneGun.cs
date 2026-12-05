using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The gun of a practice turret: the "gun" object of a drone in game/data/arena.json. When the player's ship
/// comes within range, the gun winds up for a visible moment (brief: a signaled attack, a moment to time the
/// shield), then fires one round at where the ship is, then cools down. A wind-up once begun ends in a shot, even
/// if the ship has left the range by then. Its rounds fly straight, stop at asteroids and the wall, pass through
/// drones, and hurt only the player's ship.
/// </summary>
/// <param name="Range">Pixels from the turret's center to the ship's center that start a wind-up; its rounds fly this far.</param>
/// <param name="WindUp">Seconds from the start of the wind-up to the shot.</param>
/// <param name="Cooldown">Seconds after a shot before the next wind-up can start.</param>
/// <param name="Damage">Damage of one round.</param>
/// <param name="RoundSpeed">Pixels per second of its rounds.</param>
public sealed record DroneGun(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("windUp"), JsonRequired] double WindUp,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("roundSpeed"), JsonRequired] double RoundSpeed)
{
    /// <summary>How long a round lives: it flies <see cref="Range"/> pixels.</summary>
    [JsonIgnore]
    public double RoundSeconds => Range / RoundSpeed;

    /// <param name="name">How error messages name this object, such as "drones[1].gun".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.windUp", WindUp)
            ?? DataChecks.NonNegative($"{name}.cooldown", Cooldown)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.roundSpeed", RoundSpeed);
    }
}

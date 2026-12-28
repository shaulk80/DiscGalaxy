using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A hostile gun: the "gun" object of a practice turret in an arena file (game/data/arenas) or of an enemy in
/// game/data/enemies. When the ship comes within reach, the gun winds up for a visible moment (brief: a
/// signaled attack, a moment to time the shield), then fires a burst of <see cref="Shots"/> rounds, then cools down
/// (<see cref="GunState"/>). A turret aims each round at where the ship is; an enemy's fixed gun fires along its
/// nose. The rounds fly straight, stop at asteroids and the wall, pass through targets, and hurt only the player's
/// ship (<see cref="HostileFire"/>).
/// </summary>
/// <param name="Range">Pixels from the gun to the ship's center that start a wind-up; its rounds fly this far.</param>
/// <param name="WindUp">Seconds from the start of the wind-up to the first round.</param>
/// <param name="Cooldown">Seconds after the last round of a burst before the next wind-up can start.</param>
/// <param name="Damage">Damage of one round.</param>
/// <param name="RoundSpeed">Pixels per second of its rounds.</param>
/// <param name="Shots">Rounds in a burst; left out, 1.</param>
/// <param name="ShotInterval">Seconds between the rounds of a burst; needed when there is more than one.</param>
/// <param name="AimLine">Pixels of the dashed line along an enemy's nose through its wind-up; left out, a short one.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound of each round; left out, a light or a heavy gun's by its damage.</param>
/// <param name="WindUpSound">The id of the sound its wind-up makes; left out, a light or a heavy gun's by its damage.</param>
public sealed record GunParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("windUp"), JsonRequired] double WindUp,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("roundSpeed"), JsonRequired] double RoundSpeed,
    [property: JsonPropertyName("shots")] int Shots = 1,
    [property: JsonPropertyName("shotInterval")] double ShotInterval = 0,
    [property: JsonPropertyName("aimLine")] double? AimLine = null,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("windUpSound")] string? WindUpSound = null) : IFiringCycle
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
            ?? DataChecks.Positive($"{name}.roundSpeed", RoundSpeed)
            ?? DataChecks.AtLeast($"{name}.shots", Shots, 1)
            ?? (Shots > 1 ? DataChecks.Positive($"{name}.shotInterval", ShotInterval) : null)
            ?? (AimLine is { } line ? DataChecks.Positive($"{name}.aimLine", line) : null)
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (WindUpSound is null ? null : DataChecks.Text($"{name}.windUpSound", WindUpSound));
    }
}

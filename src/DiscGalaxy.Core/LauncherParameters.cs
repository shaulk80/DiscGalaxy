using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A missile launcher, the "launcher" object of an enemy in game/data/enemies (the pirate rocket boat, decision
/// 0047). After a visible wind-up it launches a salvo of missiles that home on the player's ship
/// (<see cref="HostileMissile"/>), one after another in a fan around the line to the ship, wherever its nose points.
/// </summary>
/// <param name="Range">Pixels from the launcher to the ship's center within which a wind-up starts.</param>
/// <param name="WindUp">Seconds from the start of the wind-up to the first missile.</param>
/// <param name="Cooldown">Seconds after the last missile of a salvo before the next wind-up can start.</param>
/// <param name="Damage">Damage of one missile's blast.</param>
/// <param name="BlastRadius">Pixels from the blast to the edge of the ship's hull, or of its raised shield, that it still reaches.</param>
/// <param name="Speed">Pixels per second along the missile's heading; the launcher's own velocity is not added.</param>
/// <param name="TurnRate">Radians per second a missile turns toward the ship.</param>
/// <param name="FlightSeconds">Seconds from a missile's launch until it explodes on its own.</param>
/// <param name="MissileHull">Hull points of one missile: the damage that shoots it down.</param>
/// <param name="MissileRadius">Pixels around a missile's position that the ship's shots and blasts hit it in.</param>
/// <param name="Shots">Missiles in a salvo; left out, 1.</param>
/// <param name="ShotInterval">Seconds between the missiles of a salvo; needed when there is more than one.</param>
/// <param name="Spread">Radians of the fan the missiles of a salvo leave in (<see cref="Fan"/>); left out, 0.</param>
/// <param name="Sound">The id in game/data/sounds.json of the sound each missile makes as it leaves; left out, a missile's by its kind and weight (<see cref="FightSounds"/>).</param>
/// <param name="WindUpSound">The id of the sound its wind-up makes; left out, a light or a heavy gun's by the weight of its shots.</param>
public sealed record LauncherParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("windUp"), JsonRequired] double WindUp,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("turnRate"), JsonRequired] double TurnRate,
    [property: JsonPropertyName("flightSeconds"), JsonRequired] double FlightSeconds,
    [property: JsonPropertyName("missileHull"), JsonRequired] double MissileHull,
    [property: JsonPropertyName("missileRadius"), JsonRequired] double MissileRadius,
    [property: JsonPropertyName("shots")] int Shots = 1,
    [property: JsonPropertyName("shotInterval")] double ShotInterval = 0,
    [property: JsonPropertyName("spread")] double Spread = 0,
    [property: JsonPropertyName("sound")] string? Sound = null,
    [property: JsonPropertyName("windUpSound")] string? WindUpSound = null) : IFiringCycle
{
    /// <summary>True when the launcher may start a wind-up at a ship that far away.</summary>
    public bool Reaches(double distance)
    {
        return distance <= Range;
    }

    /// <summary>The direction a missile of a salvo leaves in.</summary>
    /// <param name="shot">Its place in the salvo, from 0.</param>
    /// <param name="aim">Unit vector to the ship, the middle of the fan.</param>
    public Vec2 Direction(int shot, Vec2 aim)
    {
        return Fan.Directions(aim, Shots, Spread)[shot];
    }

    /// <param name="name">How error messages name this object, such as "launcher".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.windUp", WindUp)
            ?? DataChecks.NonNegative($"{name}.cooldown", Cooldown)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.blastRadius", BlastRadius)
            ?? DataChecks.Positive($"{name}.speed", Speed)
            ?? DataChecks.NonNegative($"{name}.turnRate", TurnRate)
            ?? DataChecks.Positive($"{name}.flightSeconds", FlightSeconds)
            ?? DataChecks.Positive($"{name}.missileHull", MissileHull)
            ?? DataChecks.Positive($"{name}.missileRadius", MissileRadius)
            ?? DataChecks.AtLeast($"{name}.shots", Shots, 1)
            ?? (Shots > 1 ? DataChecks.Positive($"{name}.shotInterval", ShotInterval) : null)
            ?? Fan.SpreadError($"{name}.spread", Spread)
            ?? (Sound is null ? null : DataChecks.Text($"{name}.sound", Sound))
            ?? (WindUpSound is null ? null : DataChecks.Text($"{name}.windUpSound", WindUpSound));
    }
}

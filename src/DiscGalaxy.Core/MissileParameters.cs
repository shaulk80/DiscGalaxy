using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>A weapon of kind "missile": the "missile" object of a weapon in game/data/weapons.json.</summary>
/// <param name="Reload">Seconds from one launch to the next while the button is held.</param>
/// <param name="EnergyPerShot">Energy each launch takes from the shared bar; with less in the bar it does not fire.</param>
/// <param name="Damage">Hull points the blast takes from every drone in its radius.</param>
/// <param name="BlastRadius">Pixels from the blast's center to the edge of a drone it still damages.</param>
/// <param name="Speed">Pixels per second along the missile's heading; the ship's velocity is not added.</param>
/// <param name="TurnRate">Radians per second the missile turns toward its target; 0 flies straight.</param>
/// <param name="Range">
/// Pixels it flies before it explodes on its own; it lives range / speed seconds.
/// </param>
/// <param name="LockRadius">Pixels from the mouse to a drone's center within which a launch locks that drone.</param>
public sealed record MissileParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("turnRate"), JsonRequired] double TurnRate,
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("lockRadius"), JsonRequired] double LockRadius)
{
    [JsonIgnore]
    public double FlightSeconds => Range / Speed;

    /// <param name="name">How error messages name this object, such as "weapons[2].missile".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reload", Reload)
            ?? DataChecks.NonNegative($"{name}.energyPerShot", EnergyPerShot)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.blastRadius", BlastRadius)
            ?? DataChecks.Positive($"{name}.speed", Speed)
            ?? DataChecks.NonNegative($"{name}.turnRate", TurnRate)
            ?? DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.NonNegative($"{name}.lockRadius", LockRadius);
    }
}

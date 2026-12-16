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
/// <param name="LockRadius">Pixels from the mouse to a target's center within which a launch locks that target.</param>
/// <param name="Count">
/// Missiles one launch fires, each of <paramref name="Damage"/> and each locking a target of its own when there are
/// enough near the mouse (<see cref="MissileLock.Spread"/>); left out, 1 (decision 0036).
/// </param>
/// <param name="Spread">
/// Radians of the fan the missiles of one launch leave in, centered on the aim (<see cref="Fan"/>); left out, 0.
/// </param>
public sealed record MissileParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("turnRate"), JsonRequired] double TurnRate,
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("lockRadius"), JsonRequired] double LockRadius,
    [property: JsonPropertyName("count")] int Count = 1,
    [property: JsonPropertyName("spread")] double Spread = 0)
{
    [JsonIgnore]
    public double FlightSeconds => Range / Speed;

    /// <summary>The heading each missile of a launch leaves on, from one edge of the fan to the other.</summary>
    /// <param name="aim">Unit vector of the launcher's aim, the middle of the fan.</param>
    public IReadOnlyList<Vec2> Directions(Vec2 aim)
    {
        return Fan.Directions(aim, Count, Spread);
    }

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
            ?? DataChecks.NonNegative($"{name}.lockRadius", LockRadius)
            ?? DataChecks.AtLeast($"{name}.count", Count, 1)
            ?? Fan.SpreadError($"{name}.spread", Spread);
    }
}

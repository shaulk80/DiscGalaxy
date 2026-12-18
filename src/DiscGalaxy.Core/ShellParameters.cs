using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A weapon of kind "shell" (decision 0040): the "shell" object of a weapon in game/data/weapons.json. A press of the
/// fire button fires a slow shell, the next press detonates it.
/// </summary>
/// <param name="Reload">Seconds from one shell fired to the next; it runs while the shell flies.</param>
/// <param name="EnergyPerShot">Energy each shell takes from the shared bar; with less in the bar none is fired. Detonating is free.</param>
/// <param name="Damage">Hull points the blast takes from every target in its radius.</param>
/// <param name="BlastRadius">Pixels from the blast's center to the edge of a target it still damages.</param>
/// <param name="Speed">Pixels per second along the aim; the ship's velocity is not added, so it flies where the pilot points.</param>
/// <param name="Range">Pixels it flies before it explodes on its own; it lives range / speed seconds.</param>
/// <param name="ArmSeconds">Seconds after it is fired before a press can detonate it; less than its flight.</param>
public sealed record ShellParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("blastRadius"), JsonRequired] double BlastRadius,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("armSeconds"), JsonRequired] double ArmSeconds)
{
    [JsonIgnore]
    public double FlightSeconds => Range / Speed;

    /// <param name="name">How error messages name this object, such as "weapons[9].shell".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reload", Reload)
            ?? DataChecks.NonNegative($"{name}.energyPerShot", EnergyPerShot)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.blastRadius", BlastRadius)
            ?? DataChecks.Positive($"{name}.speed", Speed)
            ?? DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.NonNegative($"{name}.armSeconds", ArmSeconds)
            ?? (ArmSeconds < FlightSeconds ? null : $"'{name}.armSeconds' must be less than its flight, 'range' / 'speed' seconds.");
    }
}

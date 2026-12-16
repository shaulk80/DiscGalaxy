using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A beam that fires in pulses (decision 0037): the "pulse" object of a beam in game/data/weapons.json. A pulse hits at
/// once along the whole ray, in one step, and the beam then reloads.
/// </summary>
/// <param name="Reload">Seconds from one pulse to the next while the button is held.</param>
/// <param name="Damage">Hull points a pulse takes from the target it stops at.</param>
/// <param name="EnergyPerShot">Energy each pulse takes from the shared bar; with less in the bar it does not fire.</param>
public sealed record PulseParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot)
{
    /// <param name="name">How error messages name this object, such as "weapons[4].beam.pulse".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reload", Reload)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.NonNegative($"{name}.energyPerShot", EnergyPerShot);
    }
}

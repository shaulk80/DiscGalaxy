using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>A weapon of kind "beam": the "beam" object of a weapon in game/data/weapons.json.</summary>
/// <param name="Range">Pixels from the ship's center to the end of the ray; the first drone, asteroid or the wall cuts it short.</param>
/// <param name="DamagePerSecond">Hull points per second the beam takes from the drone it touches.</param>
/// <param name="EnergyPerSecond">
/// Energy per second taken from the shared bar while it fires. When the bar cannot pay a step, the beam goes out
/// and stays out until the button is released (like the afterburner).
/// </param>
public sealed record BeamParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("damagePerSecond"), JsonRequired] double DamagePerSecond,
    [property: JsonPropertyName("energyPerSecond"), JsonRequired] double EnergyPerSecond)
{
    /// <param name="name">How error messages name this object, such as "weapons[1].beam".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.Positive($"{name}.damagePerSecond", DamagePerSecond)
            ?? DataChecks.NonNegative($"{name}.energyPerSecond", EnergyPerSecond);
    }
}

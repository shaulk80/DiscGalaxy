using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>A weapon of kind "cannon": the "cannon" object of a weapon in game/data/weapons.json.</summary>
/// <param name="Reload">Seconds from one shot to the next while the button is held.</param>
/// <param name="EnergyPerShot">Energy each shot takes from the shared bar; with less in the bar it does not fire.</param>
/// <param name="Damage">Hull points a round takes from what it hits.</param>
/// <param name="RoundSpeed">Pixels per second, toward the aim, on top of the ship's own velocity.</param>
/// <param name="Range">
/// Pixels a round flies at <paramref name="RoundSpeed"/> before it is gone; it lives range / roundSpeed seconds,
/// so the ship's velocity carries it a little farther or shorter.
/// </param>
public sealed record CannonParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("roundSpeed"), JsonRequired] double RoundSpeed,
    [property: JsonPropertyName("range"), JsonRequired] double Range)
{
    [JsonIgnore]
    public double RoundSeconds => Range / RoundSpeed;

    /// <param name="name">How error messages name this object, such as "weapons[0].cannon".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reload", Reload)
            ?? DataChecks.NonNegative($"{name}.energyPerShot", EnergyPerShot)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.roundSpeed", RoundSpeed)
            ?? DataChecks.Positive($"{name}.range", Range);
    }
}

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
/// <param name="Pellets">Rounds one shot fires, each of <paramref name="Damage"/>; left out, 1 (decision 0032).</param>
/// <param name="Spread">
/// Radians of the fan the pellets of one shot fly in, centered on the aim and spaced evenly from edge to edge; left
/// out, 0. A shot of one round flies along the aim whatever the spread.
/// </param>
public sealed record CannonParameters(
    [property: JsonPropertyName("reload"), JsonRequired] double Reload,
    [property: JsonPropertyName("energyPerShot"), JsonRequired] double EnergyPerShot,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("roundSpeed"), JsonRequired] double RoundSpeed,
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("pellets")] int Pellets = 1,
    [property: JsonPropertyName("spread")] double Spread = 0)
{
    /// <summary>Widest fan a shot may have, a little under a half circle, so no pellet flies backward.</summary>
    private const double WidestSpread = 3;

    [JsonIgnore]
    public double RoundSeconds => Range / RoundSpeed;

    /// <summary>The flight direction of each pellet of a shot, from one edge of the fan to the other.</summary>
    /// <param name="aim">Unit vector of the gun's aim, the middle of the fan.</param>
    public IReadOnlyList<Vec2> Directions(Vec2 aim)
    {
        if (Pellets <= 1)
        {
            return [aim];
        }

        var gap = Spread / (Pellets - 1);
        return [.. Enumerable.Range(0, Pellets).Select(index => aim.Rotated((index * gap) - (Spread / 2)))];
    }

    /// <param name="name">How error messages name this object, such as "weapons[0].cannon".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.reload", Reload)
            ?? DataChecks.NonNegative($"{name}.energyPerShot", EnergyPerShot)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive($"{name}.roundSpeed", RoundSpeed)
            ?? DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.AtLeast($"{name}.pellets", Pellets, 1)
            ?? SpreadError(name);
    }

    private string? SpreadError(string name)
    {
        if (double.IsFinite(Spread) && Spread >= 0 && Spread <= WidestSpread)
        {
            return null;
        }

        return $"'{name}.spread' must be a number from 0 to {WidestSpread}.";
    }
}

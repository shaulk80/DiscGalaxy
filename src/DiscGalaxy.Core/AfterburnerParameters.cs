using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The afterburner (Shift held). The "afterburner" object of game/data/ship.json.</summary>
/// <param name="Acceleration">Speed gained per second along the nose while burning, with or without W.</param>
/// <param name="MaxSpeed">Speed limit while burning; must be above the ship's normal limit.</param>
/// <param name="EnergyPerSecond">Energy drawn from the bar per second while burning.</param>
/// <param name="Slowdown">
/// Once the burn ends, speed above the normal limit fades by this much per second, so the ship does not
/// snap back to the normal limit.
/// </param>
public sealed record AfterburnerParameters(
    [property: JsonPropertyName("acceleration"), JsonRequired] double Acceleration,
    [property: JsonPropertyName("maxSpeed"), JsonRequired] double MaxSpeed,
    [property: JsonPropertyName("energyPerSecond"), JsonRequired] double EnergyPerSecond,
    [property: JsonPropertyName("slowdown"), JsonRequired] double Slowdown)
{
    internal string? Error(double normalMaxSpeed)
    {
        return DataChecks.Positive("afterburner.acceleration", Acceleration)
            ?? DataChecks.Positive("afterburner.energyPerSecond", EnergyPerSecond)
            ?? DataChecks.Positive("afterburner.slowdown", Slowdown)
            ?? MaxSpeedError(normalMaxSpeed);
    }

    private string? MaxSpeedError(double normalMaxSpeed)
    {
        if (double.IsFinite(MaxSpeed) && MaxSpeed > normalMaxSpeed)
        {
            return null;
        }

        return "Ship data: 'afterburner.maxSpeed' must be above 'maxSpeed'.";
    }
}

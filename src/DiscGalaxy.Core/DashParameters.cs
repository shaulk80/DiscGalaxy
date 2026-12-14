using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The dash, a short burst on a double tap: sideways with Q or E, along the nose with W (decision 0010). The same
/// values serve all three directions. The "dash" object of a hull in game/data/hulls.json.
/// </summary>
/// <param name="EnergyPerDash">Energy the dash takes from the bar at once; with less in the bar, nothing happens.</param>
/// <param name="Speed">
/// Speed the dash gives at once, in its direction; speed already above it that way is kept.
/// </param>
/// <param name="Seconds">How long the burst lasts: side grip pauses and the ship keeps its speed for this long.</param>
/// <param name="Cooldown">Seconds from the start of one dash until the next one, in any direction, can start.</param>
/// <param name="DoubleTapSeconds">The longest time between the two presses of a double tap.</param>
public sealed record DashParameters(
    [property: JsonPropertyName("energyPerDash"), JsonRequired] double EnergyPerDash,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("seconds"), JsonRequired] double Seconds,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("doubleTapSeconds"), JsonRequired] double DoubleTapSeconds)
{
    /// <param name="energyCapacity">Energy of a full bar; a dash that costs more could never start.</param>
    internal string? Error(double energyCapacity)
    {
        return DataChecks.Positive("dash.energyPerDash", EnergyPerDash)
            ?? DataChecks.Positive("dash.speed", Speed)
            ?? DataChecks.Positive("dash.seconds", Seconds)
            ?? DataChecks.Positive("dash.cooldown", Cooldown)
            ?? DataChecks.Positive("dash.doubleTapSeconds", DoubleTapSeconds)
            ?? EnergyError(energyCapacity);
    }

    private string? EnergyError(double energyCapacity)
    {
        if (EnergyPerDash <= energyCapacity)
        {
            return null;
        }

        return $"'dash.energyPerDash' must not be above 'energy.capacity' ({energyCapacity:0.#}).";
    }
}

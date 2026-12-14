using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// What the flight model (<see cref="ShipMotion"/>) needs of a ship: its engines, its speed limit, its turn rate and
/// how flight assist holds it. The player's ship takes them from the top level of its hull in game/data/hulls.json
/// (<see cref="ShipParameters.Flight"/>), an enemy from the "flight" object of its entry in game/data/enemies.json.
/// </summary>
/// <param name="Acceleration">Speed gained per second at full thrust.</param>
/// <param name="BrakeDeceleration">Speed lost per second at full brake; braking stops the ship, it never reverses it.</param>
/// <param name="StrafeAcceleration">Speed gained sideways per second at full strafe.</param>
/// <param name="MaxSpeed">Speed limit.</param>
/// <param name="TurnRate">Radians per second at full turn input.</param>
/// <param name="AssistDrag">
/// With flight assist on, the aether takes this fraction of the speed per second, as an exponential decay
/// (0 keeps the ship drifting forever).
/// </param>
/// <param name="AssistMode">How flight assist holds the ship besides the drag: "drag", "sideGrip" or "steering".</param>
/// <param name="AssistGrip">For "sideGrip": fraction of the sideways speed lost per second, as an exponential decay.</param>
/// <param name="AssistSteerRate">For "steering": radians per second the velocity turns toward the nose.</param>
public sealed record FlightParameters(
    [property: JsonPropertyName("acceleration"), JsonRequired] double Acceleration,
    [property: JsonPropertyName("brakeDeceleration"), JsonRequired] double BrakeDeceleration,
    [property: JsonPropertyName("strafeAcceleration"), JsonRequired] double StrafeAcceleration,
    [property: JsonPropertyName("maxSpeed"), JsonRequired] double MaxSpeed,
    [property: JsonPropertyName("turnRate"), JsonRequired] double TurnRate,
    [property: JsonPropertyName("assistDrag"), JsonRequired] double AssistDrag,
    [property: JsonPropertyName("assistMode"), JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<FlightAssistMode>))] FlightAssistMode AssistMode,
    [property: JsonPropertyName("assistGrip"), JsonRequired] double AssistGrip,
    [property: JsonPropertyName("assistSteerRate"), JsonRequired] double AssistSteerRate)
{
    /// <summary>The afterburner, or null for a ship without one: its speed above <see cref="MaxSpeed"/> is cut at once.</summary>
    [JsonIgnore]
    public AfterburnerParameters? Afterburner { get; init; }

    /// <param name="prefix">How error messages name this object, such as "enemies[0].flight", or empty for the top level.</param>
    internal string? Error(string prefix)
    {
        return DataChecks.Positive(Name(prefix, "acceleration"), Acceleration)
            ?? DataChecks.Positive(Name(prefix, "brakeDeceleration"), BrakeDeceleration)
            ?? DataChecks.Positive(Name(prefix, "strafeAcceleration"), StrafeAcceleration)
            ?? DataChecks.Positive(Name(prefix, "maxSpeed"), MaxSpeed)
            ?? DataChecks.Positive(Name(prefix, "turnRate"), TurnRate)
            ?? DataChecks.NonNegative(Name(prefix, "assistDrag"), AssistDrag)
            ?? DataChecks.NonNegative(Name(prefix, "assistGrip"), AssistGrip)
            ?? DataChecks.NonNegative(Name(prefix, "assistSteerRate"), AssistSteerRate)
            ?? AssistModeError(prefix);
    }

    private string? AssistModeError(string prefix)
    {
        // The enum converter also accepts numbers, so a value outside the enum can arrive here.
        if (Enum.IsDefined(AssistMode))
        {
            return null;
        }

        return $"'{Name(prefix, "assistMode")}' must be \"drag\", \"sideGrip\" or \"steering\".";
    }

    private static string Name(string prefix, string property)
    {
        return prefix.Length == 0 ? property : $"{prefix}.{property}";
    }
}

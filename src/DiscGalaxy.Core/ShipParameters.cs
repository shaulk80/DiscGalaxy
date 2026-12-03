using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Tuning values of a ship. They are loaded from a data file (game/data/ship.json, decision 0004), never written in code.
/// </summary>
/// <param name="Acceleration">Speed gained per second at full thrust (W).</param>
/// <param name="BrakeDeceleration">Speed lost per second at full brake (S); braking stops the ship, it never reverses it.</param>
/// <param name="StrafeAcceleration">Speed gained sideways per second at full strafe (Q, E).</param>
/// <param name="MaxSpeed">Speed limit.</param>
/// <param name="TurnRate">Radians per second at full turn input (A, D).</param>
/// <param name="AssistDrag">
/// With flight assist on, the aether takes this fraction of the speed per second, as an exponential decay
/// (0 keeps the ship drifting forever). Drift (Ctrl) turns it off.
/// </param>
/// <param name="AssistMode">How flight assist holds the ship besides the drag: "drag", "sideGrip" or "steering".</param>
/// <param name="AssistGrip">For "sideGrip": fraction of the sideways speed lost per second, as an exponential decay.</param>
/// <param name="AssistSteerRate">For "steering": radians per second the velocity turns toward the nose.</param>
/// <param name="Energy">The shared energy bar ("energy" object).</param>
/// <param name="Afterburner">The afterburner, Shift ("afterburner" object).</param>
public sealed record ShipParameters(
    [property: JsonPropertyName("acceleration"), JsonRequired] double Acceleration,
    [property: JsonPropertyName("brakeDeceleration"), JsonRequired] double BrakeDeceleration,
    [property: JsonPropertyName("strafeAcceleration"), JsonRequired] double StrafeAcceleration,
    [property: JsonPropertyName("maxSpeed"), JsonRequired] double MaxSpeed,
    [property: JsonPropertyName("turnRate"), JsonRequired] double TurnRate,
    [property: JsonPropertyName("assistDrag"), JsonRequired] double AssistDrag,
    [property: JsonPropertyName("assistMode"), JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<FlightAssistMode>))] FlightAssistMode AssistMode,
    [property: JsonPropertyName("assistGrip"), JsonRequired] double AssistGrip,
    [property: JsonPropertyName("assistSteerRate"), JsonRequired] double AssistSteerRate,
    [property: JsonPropertyName("energy"), JsonRequired] EnergyParameters Energy,
    [property: JsonPropertyName("afterburner"), JsonRequired] AfterburnerParameters Afterburner)
{
    /// <summary>The same ship with the next flight assist mode, wrapping around (F5 in the arena while M2 runs).</summary>
    public ShipParameters WithNextAssistMode()
    {
        var modes = Enum.GetValues<FlightAssistMode>();
        var next = (Array.IndexOf(modes, AssistMode) + 1) % modes.Length;
        return this with { AssistMode = modes[next] };
    }

    public static Result<ShipParameters> Parse(string json)
    {
        ShipParameters? parameters;
        try
        {
            parameters = JsonSerializer.Deserialize<ShipParameters>(json);
        }
        catch (JsonException exception)
        {
            return Result<ShipParameters>.Fail($"Ship data is not valid JSON: {exception.Message}");
        }

        if (parameters is null)
        {
            return Result<ShipParameters>.Fail("Ship data is empty.");
        }

        return parameters.Validate();
    }

    private Result<ShipParameters> Validate()
    {
        var error = DataChecks.Positive("acceleration", Acceleration)
            ?? DataChecks.Positive("brakeDeceleration", BrakeDeceleration)
            ?? DataChecks.Positive("strafeAcceleration", StrafeAcceleration)
            ?? DataChecks.Positive("maxSpeed", MaxSpeed)
            ?? DataChecks.Positive("turnRate", TurnRate)
            ?? DataChecks.NonNegative("assistDrag", AssistDrag)
            ?? DataChecks.NonNegative("assistGrip", AssistGrip)
            ?? DataChecks.NonNegative("assistSteerRate", AssistSteerRate)
            ?? AssistModeError()
            ?? EnergyError()
            ?? AfterburnerError();
        if (error is not null)
        {
            return Result<ShipParameters>.Fail(error);
        }

        return Result<ShipParameters>.Ok(this);
    }

    private string? AssistModeError()
    {
        // The enum converter also accepts numbers, so a value outside the enum can arrive here.
        if (Enum.IsDefined(AssistMode))
        {
            return null;
        }

        return "Ship data: 'assistMode' must be \"drag\", \"sideGrip\" or \"steering\".";
    }

    private string? EnergyError()
    {
        // "energy": null passes JsonRequired, so the nested object can be null here despite its type.
        if (Energy is null)
        {
            return DataChecks.Missing("energy");
        }

        return Energy.Error();
    }

    private string? AfterburnerError()
    {
        if (Afterburner is null)
        {
            return DataChecks.Missing("afterburner");
        }

        return Afterburner.Error(MaxSpeed);
    }
}

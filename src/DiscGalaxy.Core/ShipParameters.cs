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
/// <param name="Hull">
/// The hull outline ("hull" list of x, y corners, at least three): drawn as the ship and used as its shape when it
/// meets the arena wall or an asteroid.
/// </param>
/// <param name="Slots">
/// The weapon slots ("slots" list of weapon ids from game/data/weapons.json, 2 to 4, repeats allowed), in the
/// order of the keys 1 to 4.
/// </param>
/// <param name="HullPoints">
/// Hull points ("hullPoints"); every fight starts with all of them, and the fight is lost when they are gone.
/// Damage lasts until the fight ends.
/// </param>
/// <param name="Shield">The shield, right button held ("shield" object).</param>
/// <param name="Dash">The dash, a double tap of Q or E ("dash" object).</param>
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
    [property: JsonPropertyName("afterburner"), JsonRequired] AfterburnerParameters Afterburner,
    [property: JsonPropertyName("hull"), JsonRequired] IReadOnlyList<HullPoint> Hull,
    [property: JsonPropertyName("slots"), JsonRequired] IReadOnlyList<string> Slots,
    [property: JsonPropertyName("hullPoints"), JsonRequired] double HullPoints,
    [property: JsonPropertyName("shield"), JsonRequired] ShieldParameters Shield,
    [property: JsonPropertyName("dash"), JsonRequired] DashParameters Dash)
{
    private const int MinHullCorners = 3;

    private const int MinSlots = 2;

    private const int MaxSlots = 4;

    /// <summary>The hull outline in ship coordinates (nose along +X).</summary>
    [JsonIgnore]
    public Polygon HullShape => new(Hull.Select(corner => corner.Point).ToList());

    public static Result<ShipParameters> Parse(string json)
    {
        return TuningData.Parse<ShipParameters>(json, "Ship data", parameters => parameters.Error());
    }

    private string? Error()
    {
        return DataChecks.Positive("acceleration", Acceleration)
            ?? DataChecks.Positive("brakeDeceleration", BrakeDeceleration)
            ?? DataChecks.Positive("strafeAcceleration", StrafeAcceleration)
            ?? DataChecks.Positive("maxSpeed", MaxSpeed)
            ?? DataChecks.Positive("turnRate", TurnRate)
            ?? DataChecks.NonNegative("assistDrag", AssistDrag)
            ?? DataChecks.NonNegative("assistGrip", AssistGrip)
            ?? DataChecks.NonNegative("assistSteerRate", AssistSteerRate)
            ?? DataChecks.Positive("hullPoints", HullPoints)
            ?? HullError()
            ?? SlotsError()
            ?? AssistModeError()
            ?? EnergyError()
            ?? AfterburnerError()
            ?? (Shield is null ? DataChecks.Missing("shield") : Shield.Error(HullShape.Reach))
            ?? (Dash is null ? DataChecks.Missing("dash") : Dash.Error(Energy.Capacity));
    }

    private string? HullError()
    {
        // "hull": null and null entries pass JsonRequired, so they can be null here despite the types.
        if (Hull is null || Hull.Count < MinHullCorners)
        {
            return $"'hull' must be a list of at least {MinHullCorners} corners.";
        }

        var error = DataChecks.Entries("hull", Hull, (corner, name) => corner.Error(name));
        if (error is not null)
        {
            return error;
        }

        if (HullShape.Area <= 0)
        {
            return "'hull' must enclose an area (its corners must not lie on one line).";
        }

        return null;
    }

    private string? SlotsError()
    {
        // "slots": null and null entries pass JsonRequired, so they can be null here despite the types.
        if (Slots is null || Slots.Count < MinSlots || Slots.Count > MaxSlots)
        {
            return $"'slots' must be a list of {MinSlots} to {MaxSlots} weapon ids.";
        }

        return Slots.Select((id, index) => DataChecks.Text($"slots[{index}]", id)).FirstOrDefault(error => error is not null);
    }

    private string? AssistModeError()
    {
        // The enum converter also accepts numbers, so a value outside the enum can arrive here.
        if (Enum.IsDefined(AssistMode))
        {
            return null;
        }

        return "'assistMode' must be \"drag\", \"sideGrip\" or \"steering\".";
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

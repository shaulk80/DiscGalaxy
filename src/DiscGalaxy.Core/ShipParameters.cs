using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Tuning values of one hull the player can fly, an entry of the "hulls" list of game/data/hulls.json (decisions
/// 0004 and 0029), never written in code.
/// </summary>
/// <param name="Id">Unique key, such as "balanced".</param>
/// <param name="Name">Shown to the player, such as "Balanced".</param>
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
/// The weapon slots ("slots" list of 2 to 4 objects), in the order of the keys 1 to 4: each with its mount, its gun
/// pod and its starting weapon; several slots may start with the same weapon.
/// </param>
/// <param name="HullPoints">
/// Hull points ("hullPoints"); every fight starts with all of them, and the fight is lost when they are gone.
/// Damage lasts until the fight ends.
/// </param>
/// <param name="Shield">The shield, right button held ("shield" object).</param>
/// <param name="Dash">The dash, a double tap of Q or E ("dash" object).</param>
/// <param name="Mounts">Where the engine and the side thrusters sit on the hull ("mounts" object).</param>
/// <param name="HeavyWeapons">
/// Whether its slots take heavy weapons (<see cref="WeaponParameters.Heavy"/>, "heavyWeapons"); left out, true
/// (decision 0032).
/// </param>
/// <param name="Signature">The hull's signature system, used with F ("signature" object); left out, none (decision 0033).</param>
/// <param name="Mass">Its mass as a share of the balanced hull's ("mass"): how little loose debris it bumps slows it (<see cref="LooseDebris"/>); left out, 1. Bumps with targets do not ask for it.</param>
public sealed record ShipParameters(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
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
    [property: JsonPropertyName("slots"), JsonRequired] IReadOnlyList<HullSlot> Slots,
    [property: JsonPropertyName("hullPoints"), JsonRequired] double HullPoints,
    [property: JsonPropertyName("shield"), JsonRequired] ShieldParameters Shield,
    [property: JsonPropertyName("dash"), JsonRequired] DashParameters Dash,
    [property: JsonPropertyName("mounts"), JsonRequired] ShipMounts Mounts,
    [property: JsonPropertyName("heavyWeapons")] bool HeavyWeapons = true,
    [property: JsonPropertyName("signature")] SignatureParameters? Signature = null,
    [property: JsonPropertyName("mass")] double Mass = 1)
{
    private const int MinSlots = 2;

    private const int MaxSlots = 4;

    /// <summary>What the flight model needs: the values above and the afterburner (<see cref="ShipMotion"/>).</summary>
    [JsonIgnore]
    public FlightParameters Flight => new(Acceleration, BrakeDeceleration, StrafeAcceleration, MaxSpeed, TurnRate, AssistDrag, AssistMode, AssistGrip, AssistSteerRate)
    {
        Afterburner = Afterburner,
    };

    /// <summary>The hull outline in ship coordinates (nose along +X).</summary>
    [JsonIgnore]
    public Polygon HullShape => HullPoint.Outline(Hull);

    /// <summary>The weapon each slot starts with, in slot order.</summary>
    [JsonIgnore]
    public IReadOnlyList<string> StartingWeapons => [.. Slots.Select(slot => slot.Weapon)];

    /// <summary>Where each slot fires from and how it aims, in slot order.</summary>
    [JsonIgnore]
    public IReadOnlyList<Hardpoint> Hardpoints => [.. Slots.Select(slot => slot.Hardpoint)];

    /// <summary>The range checks of this hull; the messages name its values without the hull (<see cref="HullCatalog"/> adds it).</summary>
    internal string? Error()
    {
        return DataChecks.Text("id", Id)
            ?? DataChecks.Text("name", Name)
            ?? Flight.Error(string.Empty)
            ?? DataChecks.Positive("hullPoints", HullPoints)
            ?? DataChecks.Positive("mass", Mass)
            ?? HullPoint.OutlineError("hull", Hull)
            ?? SlotsError()
            ?? EnergyError()
            ?? AfterburnerError()
            ?? (Shield is null ? DataChecks.Missing("shield") : Shield.Error(HullShape.Reach))
            ?? (Dash is null ? DataChecks.Missing("dash") : Dash.Error(Energy.Capacity))
            ?? (Mounts is null ? DataChecks.Missing("mounts") : Mounts.Error(HullShape))
            ?? Signature?.Error(Energy.Capacity);
    }

    private string? SlotsError()
    {
        // "slots": null and null entries pass JsonRequired, so they can be null here despite the types.
        if (Slots is null || Slots.Count < MinSlots || Slots.Count > MaxSlots)
        {
            return $"'slots' must be a list of {MinSlots} to {MaxSlots} slots.";
        }

        var hull = HullShape;
        return DataChecks.Entries("slots", Slots, (slot, name) => slot.Error(name, hull));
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

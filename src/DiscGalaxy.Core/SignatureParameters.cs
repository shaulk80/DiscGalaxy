using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A hull's signature system, used with F (brief: each hull has one of its own, fed by the shared energy bar;
/// decision 0033): pressing F starts it when its cooldown is over and the bar holds its price, which it takes at once.
/// It then runs for a while, and some kinds have an aftermath. The "signature" object of a hull in
/// game/data/hulls.json; a hull without one does nothing on F.
/// </summary>
/// <param name="Kind">What it does: "overcharge", "ram" or "reflect".</param>
/// <param name="Name">Shown to the player, such as "Overcharge".</param>
/// <param name="Energy">Energy it takes from the bar when it starts; with less in the bar, nothing happens.</param>
/// <param name="Seconds">How long it runs once started.</param>
/// <param name="Cooldown">
/// Seconds from its start until it can start again; at least as long as it runs and its aftermath, so it never
/// starts while either lasts.
/// </param>
/// <param name="Overcharge">The values of Overcharge; required when the kind is "overcharge".</param>
/// <param name="Ram">The values of Ram; required when the kind is "ram".</param>
/// <param name="Reflect">The values of Reflect; required when the kind is "reflect".</param>
public sealed record SignatureParameters(
    [property: JsonPropertyName("kind"), JsonRequired, JsonConverter(typeof(JsonStringEnumConverter<SignatureKind>))] SignatureKind Kind,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("energy"), JsonRequired] double Energy,
    [property: JsonPropertyName("seconds"), JsonRequired] double Seconds,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown,
    [property: JsonPropertyName("overcharge")] OverchargeParameters? Overcharge = null,
    [property: JsonPropertyName("ram")] RamParameters? Ram = null,
    [property: JsonPropertyName("reflect")] ReflectParameters? Reflect = null)
{
    private const string Prefix = "signature";

    /// <summary>Seconds of its aftermath, which begins when it stops running: Overcharge's stalled recharge; 0 for none.</summary>
    [JsonIgnore]
    public double AfterSeconds => Kind == SignatureKind.Overcharge ? Overcharge?.StallSeconds ?? 0 : 0;

    /// <param name="energyCapacity">Energy of a full bar; a system that costs more could never start.</param>
    internal string? Error(double energyCapacity)
    {
        return DataChecks.Text($"{Prefix}.name", Name)
            ?? DataChecks.Positive($"{Prefix}.energy", Energy)
            ?? DataChecks.Positive($"{Prefix}.seconds", Seconds)
            ?? KindError()
            ?? EnergyError(energyCapacity)
            ?? CooldownError();
    }

    private string? KindError()
    {
        return Kind switch
        {
            SignatureKind.Overcharge => Overcharge is null ? DataChecks.Missing($"{Prefix}.overcharge") : Overcharge.Error($"{Prefix}.overcharge"),
            SignatureKind.Ram => Ram is null ? DataChecks.Missing($"{Prefix}.ram") : Ram.Error($"{Prefix}.ram"),
            SignatureKind.Reflect => Reflect is null ? DataChecks.Missing($"{Prefix}.reflect") : Reflect.Error($"{Prefix}.reflect"),

            // The enum converter also accepts numbers, so a value outside the enum can arrive here.
            _ => $"'{Prefix}.kind' must be \"overcharge\", \"ram\" or \"reflect\".",
        };
    }

    private string? EnergyError(double energyCapacity)
    {
        if (Energy <= energyCapacity)
        {
            return null;
        }

        return $"'{Prefix}.energy' must not be above 'energy.capacity' ({energyCapacity:0.#}).";
    }

    private string? CooldownError()
    {
        var least = Seconds + AfterSeconds;
        if (double.IsFinite(Cooldown) && Cooldown >= least)
        {
            return null;
        }

        return $"'{Prefix}.cooldown' must be at least as long as it runs and its aftermath ({least:0.##} s).";
    }
}

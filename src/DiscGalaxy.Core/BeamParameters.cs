using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A weapon of kind "beam": the "beam" object of a weapon in game/data/weapons.json. A beam either burns while the
/// button is held, paid per second, or fires in pulses with a reload (<see cref="Pulse"/>, decision 0037).
/// </summary>
/// <param name="Range">Pixels from the gun pod to the end of the ray; the first target, asteroid or the wall cuts it short.</param>
/// <param name="DamagePerSecond">
/// Hull points per second a held beam takes from each target it touches; required unless the beam fires in pulses,
/// and then left out.
/// </param>
/// <param name="EnergyPerSecond">
/// Energy per second a held beam takes from the shared bar while it fires; required unless the beam fires in pulses,
/// and then left out. When the bar cannot pay a step, the beam goes out and stays out until the button is released
/// (like the afterburner).
/// </param>
/// <param name="Width">
/// Pixels across the strip the beam burns (decision 0037); left out, 0: a ray that stops at the first target it meets.
/// A wide beam hits every target in its strip and passes through them; asteroids and the wall still give cover.
/// </param>
/// <param name="Pulse">The pulse it fires instead of burning while the button is held; left out, a held beam.</param>
public sealed record BeamParameters(
    [property: JsonPropertyName("range"), JsonRequired] double Range,
    [property: JsonPropertyName("damagePerSecond")] double? DamagePerSecond = null,
    [property: JsonPropertyName("energyPerSecond")] double? EnergyPerSecond = null,
    [property: JsonPropertyName("width")] double Width = 0,
    [property: JsonPropertyName("pulse")] PulseParameters? Pulse = null)
{
    /// <summary>True for a beam that burns while the button is held, false for one that fires pulses.</summary>
    [JsonIgnore]
    public bool IsHeld => Pulse is null;

    /// <summary>Seconds between pulses; 0 for a held beam, which has no reload.</summary>
    [JsonIgnore]
    public double Reload => Pulse?.Reload ?? 0;

    /// <summary>Energy a pulse costs, or what a held beam costs in a step of this length.</summary>
    public double EnergyCost(double deltaSeconds)
    {
        return Pulse?.EnergyPerShot ?? ((EnergyPerSecond ?? 0) * deltaSeconds);
    }

    /// <summary>Damage a pulse does, or a held beam's share in a step of this length.</summary>
    public double Damage(double deltaSeconds)
    {
        return Pulse?.Damage ?? ((DamagePerSecond ?? 0) * deltaSeconds);
    }

    /// <param name="name">How error messages name this object, such as "weapons[1].beam".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.range", Range)
            ?? DataChecks.NonNegative($"{name}.width", Width)
            ?? (Pulse is null ? HeldError(name) : PulseError(name, Pulse));
    }

    private string? HeldError(string name)
    {
        return DataChecks.Positive($"{name}.damagePerSecond", DamagePerSecond ?? 0)
            ?? DataChecks.NonNegative($"{name}.energyPerSecond", EnergyPerSecond ?? -1);
    }

    private string? PulseError(string name, PulseParameters pulse)
    {
        if (DamagePerSecond is not null || EnergyPerSecond is not null)
        {
            return $"'{name}' fires pulses, so it takes no 'damagePerSecond' or 'energyPerSecond'.";
        }

        return pulse.Error($"{name}.pulse");
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Self-repair: the "repair" object of an enemy's entry in game/data/enemies.json (the Rustborn raider). Once it has
/// gone <see cref="Delay"/> seconds without a hit, it restores <see cref="PerSecond"/> hull points a second, but only
/// <see cref="Share"/> of the damage it ever took can come back (<see cref="RepairState"/>), so steady fire wears it
/// down for good and keeps it from repairing at all. A mender (<see cref="MendPart"/>, decision 0048) can restore the same
/// part, whether the enemy was just hit or not.
/// </summary>
/// <param name="Delay">Seconds without a hit before repairs start.</param>
/// <param name="PerSecond">Hull points restored per second; 0 for an enemy that does not repair itself, only through a mender.</param>
/// <param name="Share">The part of each hit's damage that repairs can restore, 0 to 1.</param>
public sealed record RepairParameters(
    [property: JsonPropertyName("delay"), JsonRequired] double Delay,
    [property: JsonPropertyName("perSecond"), JsonRequired] double PerSecond,
    [property: JsonPropertyName("share"), JsonRequired] double Share)
{
    /// <param name="name">How error messages name this object, such as "enemies[2].repair".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.delay", Delay)
            ?? DataChecks.NonNegative($"{name}.perSecond", PerSecond)
            ?? DataChecks.Fraction($"{name}.share", Share);
    }
}

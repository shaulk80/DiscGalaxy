using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How an enemy holds its attack back while the player's shield is up (decision 0044): the "shieldWait" object of a
/// "standoff" or a "hold" part in game/data/enemies.json. An attack that is due waits for the shield to drop, then
/// starts at once; when its patience runs out first, it starts against the raised shield. Only the start of an attack
/// waits, never a signal that has begun.
/// </summary>
/// <param name="ShieldReaction">Seconds the shield must be up before it is noticed; an attack due sooner starts as if it were down.</param>
/// <param name="MaxSeconds">The longest one attack is held back, counted from when it was due.</param>
public sealed record ShieldWaitParameters(
    [property: JsonPropertyName("shieldReaction"), JsonRequired] double ShieldReaction,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds)
{
    /// <summary>The phase state with the step's wait in it (<see cref="PhaseState.HoldsBack"/>, <see cref="PhaseState.HeldBackSeconds"/>).</summary>
    /// <param name="due">True when the attack would start now if the shield were down.</param>
    internal PhaseState Counted(PhaseState phase, bool due, Surroundings around, double deltaSeconds)
    {
        var noticed = around.ShieldSeconds > 0 && around.ShieldSeconds >= ShieldReaction;
        var holdsBack = noticed && phase.HeldBackSeconds < MaxSeconds;
        var waited = holdsBack && due ? deltaSeconds : 0;
        return phase with { HoldsBack = holdsBack, HeldBackSeconds = phase.HeldBackSeconds + waited };
    }

    /// <param name="name">How error messages name this object, such as "enemies[1].phases[0].standoff.shieldWait".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.shieldReaction", ShieldReaction)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }
}

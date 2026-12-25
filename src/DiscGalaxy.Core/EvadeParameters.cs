using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How an enemy uses its cloak to get away (decision 0059): the "evade" object of a "cloak" in game/data/enemies. It cloaks
/// at once, though its cloak has not recovered yet, when it notices a missile locked on it (<see cref="MissileWatch"/>) or
/// has taken enough hits in plain sight; not while it warns of an attack or fires. While an enemy that evades is cloaked,
/// whatever made it cloak, missiles lose their lock on it (<see cref="ITarget.ShakesLocks"/>).
/// </summary>
/// <param name="MissileReaction">Seconds after its launch a missile is noticed; one that arrives sooner hits.</param>
/// <param name="HullLost">Hull points it loses in plain sight, since its last cloak, before it gets away from the fire.</param>
/// <param name="Cooldown">Seconds after it got away before it can do so again; its cloak recovers meanwhile as ever.</param>
public sealed record EvadeParameters(
    [property: JsonPropertyName("missileReaction"), JsonRequired] double MissileReaction,
    [property: JsonPropertyName("hullLost"), JsonRequired] double HullLost,
    [property: JsonPropertyName("cooldown"), JsonRequired] double Cooldown)
{
    /// <param name="name">How error messages name this object, such as "cloak.evade".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.missileReaction", MissileReaction)
            ?? DataChecks.Positive($"{name}.hullLost", HullLost)
            ?? DataChecks.Positive($"{name}.cooldown", Cooldown);
    }
}

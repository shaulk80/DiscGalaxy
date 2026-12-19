using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How a gathering swarm scatters from a missile (decision 0043): the "scatter" object of a "regroup" part in
/// game/data/enemies.json. Once a missile locked on one of the swarm is noticed (<see cref="MissileWatch"/>), each member
/// dashes away from the one it is locked on, until the missile is gone (<see cref="PassPilot.ScatterBearing"/>).
/// </summary>
/// <param name="MissileReaction">Seconds after its launch a missile is noticed; one that arrives sooner finds the swarm gathered.</param>
/// <param name="Speed">Pixels per second the dash gives at once, whatever way the nose points, on the terms of the player's Ram (<see cref="ShipMotion.Lunge"/>).</param>
public sealed record ScatterParameters(
    [property: JsonPropertyName("missileReaction"), JsonRequired] double MissileReaction,
    [property: JsonPropertyName("speed"), JsonRequired] double Speed)
{
    /// <param name="name">How error messages name this object, such as "enemies[0].phases[2].regroup.scatter".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.missileReaction", MissileReaction)
            ?? DataChecks.Positive($"{name}.speed", Speed);
    }
}

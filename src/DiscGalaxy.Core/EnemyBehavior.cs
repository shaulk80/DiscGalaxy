using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How an enemy flies and when it shoots: the "behavior" object of its entry in game/data/enemies.json. The pilot
/// (<see cref="EnemyPilot"/>) turns the nose onto a lead point on the player's ship, closes in to
/// <see cref="KeepDistance"/> and holds there, and starts its gun's wind-up when the ship is in range and the nose
/// is within <see cref="FireCone"/> of the lead point.
/// </summary>
/// <param name="KeepDistance">Pixels from the player's ship it closes to; nearer, it brakes.</param>
/// <param name="FireCone">Radians the lead point may be off the nose for a wind-up to start (half the cone).</param>
public sealed record EnemyBehavior(
    [property: JsonPropertyName("keepDistance"), JsonRequired] double KeepDistance,
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone)
{
    /// <param name="name">How error messages name this object, such as "enemies[0].behavior".</param>
    internal string? Error(string name)
    {
        return DataChecks.NonNegative($"{name}.keepDistance", KeepDistance)
            ?? DataChecks.Positive($"{name}.fireCone", FireCone);
    }
}

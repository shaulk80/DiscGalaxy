using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One named phase of an enemy, an entry of its "phases" list in game/data/enemies.json (decision 0041): one behavior
/// part with its values, and the phases that follow it. The first phase of the list starts the fight.
/// </summary>
/// <param name="Name">Its own name among the enemy's phases, such as "stand-off".</param>
/// <param name="Standoff">The part that holds off at a middle distance and fires.</param>
/// <param name="OnSuccess">The phase that follows when the part succeeds; left out, this phase starts again.</param>
/// <param name="OnMiss">The phase that follows when the part ends without success; left out, this phase starts again.</param>
public sealed record EnemyPhase(
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("standoff")] StandoffPart? Standoff = null,
    [property: JsonPropertyName("onSuccess")] string? OnSuccess = null,
    [property: JsonPropertyName("onMiss")] string? OnMiss = null)
{
    /// <summary>The part it uses; null only for a phase the data checks would refuse, which then flies without input.</summary>
    [JsonIgnore]
    public IPhasePart? Part => Standoff;

    /// <param name="name">How error messages name this entry, such as "enemies[1].phases[0]".</param>
    /// <param name="phases">All phases of the enemy, which the following phases must be among.</param>
    internal string? Error(string name, IReadOnlyList<EnemyPhase> phases)
    {
        return DataChecks.Text($"{name}.name", Name)
            ?? (Standoff is null ? $"'{name}' must have a part: 'standoff'." : Standoff.Error($"{name}.standoff"))
            ?? FollowingError($"{name}.onSuccess", OnSuccess, phases)
            ?? FollowingError($"{name}.onMiss", OnMiss, phases);
    }

    private static string? FollowingError(string name, string? following, IReadOnlyList<EnemyPhase> phases)
    {
        // An entry the JSON set to null can be in the list here; it is refused when its own turn comes.
        if (following is null || phases.Any(phase => phase?.Name == following))
        {
            return null;
        }

        return $"'{name}' names '{following}', which is not a phase of this enemy.";
    }
}

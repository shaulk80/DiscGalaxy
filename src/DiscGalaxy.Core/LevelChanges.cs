using System.Text.Json;
using System.Text.Json.Nodes;

namespace DiscGalaxy.Core;

/// <summary>
/// Puts the changes of a difficulty level into an enemy's values (<see cref="EnemyLevels"/>): a change is laid out as
/// the enemy is, down to the values that differ, and what it leaves out stays. The enemy's phases are a list, so a
/// change names the phase: <c>"phases": { "run-in": { "runIn": { "fireCone": 0.2 } } }</c>. A level cannot add or
/// remove a phase. Any other list, such as a mortar's spots, has no names to go by, so a change gives the whole list.
/// </summary>
internal static class LevelChanges
{
    /// <summary>The list whose entries a change names.</summary>
    private const string PhasesKey = "phases";

    /// <summary>Changes the values in place; returns an error message, or null when every change found its value.</summary>
    /// <param name="values">The enemy's values, or an object within them; a value left out is there as null.</param>
    /// <param name="name">How error messages name the changes, such as "enemies[0].levels.hard".</param>
    public static string? Apply(JsonObject values, JsonElement changes, string name)
    {
        if (changes.ValueKind != JsonValueKind.Object)
        {
            return DataChecks.Missing(name);
        }

        return changes.EnumerateObject()
            .Select(change => ApplyOne(values, change, $"{name}.{change.Name}"))
            .FirstOrDefault(error => error is not null);
    }

    private static string? ApplyOne(JsonObject values, JsonProperty change, string name)
    {
        if (!values.TryGetPropertyValue(change.Name, out var current))
        {
            return $"'{name}' is not a value of an enemy.";
        }

        if (change.Value.ValueKind == JsonValueKind.Null)
        {
            return $"'{name}' must have a value, or be left out to keep the enemy's own.";
        }

        switch (current)
        {
            case JsonObject inner:
                return Apply(inner, change.Value, name);
            case JsonArray phases when change.Name == PhasesKey:
                return ApplyToPhases(phases, change.Value, name);
            default:
                values[change.Name] = JsonSerializer.SerializeToNode(change.Value);
                return null;
        }
    }

    /// <summary>Applies an object with a change per phase, by the phase's name.</summary>
    private static string? ApplyToPhases(JsonArray phases, JsonElement changes, string name)
    {
        if (changes.ValueKind != JsonValueKind.Object)
        {
            return $"'{name}' must be an object that names the phases it changes.";
        }

        return changes.EnumerateObject()
            .Select(change => ApplyToPhase(phases, change, name))
            .FirstOrDefault(error => error is not null);
    }

    private static string? ApplyToPhase(JsonArray phases, JsonProperty change, string name)
    {
        var phase = phases.OfType<JsonObject>().FirstOrDefault(phase => (string?)phase["name"] == change.Name);
        return phase is null
            ? $"'{name}' names '{change.Name}', which is not a phase of this enemy."
            : Apply(phase, change.Value, $"{name}.{change.Name}");
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One named phase of an enemy, an entry of its "phases" list in game/data/enemies (decision 0041): one behavior
/// part with its values, and the phases that follow it. The first phase of the list starts the fight.
/// </summary>
/// <param name="Name">Its own name among the enemy's phases, such as "stand-off".</param>
/// <param name="Standoff">The part that holds off at a middle distance and fires.</param>
/// <param name="RunIn">The part that flies at the ship and fires one burst.</param>
/// <param name="BreakAway">The part that flies on past the ship.</param>
/// <param name="Regroup">The part that gathers with the swarm behind the ship.</param>
/// <param name="Flank">The part that swings out to a side of the ship.</param>
/// <param name="Hold">The part that waits off the ship between attacks.</param>
/// <param name="Signal">The part that warns of a rush.</param>
/// <param name="Rush">The part that flies at the ship to strike it at point-blank range.</param>
/// <param name="Retreat">The part that flies back out after an attack.</param>
/// <param name="Bombard">The part that shells the ship from afar with a mortar.</param>
/// <param name="Skirmish">The part that circles the ship at a distance and launches missiles.</param>
/// <param name="Mend">The part that repairs another enemy through a link.</param>
/// <param name="Lay">The part that circles the ship and leaves mines behind.</param>
/// <param name="Sides">The part that takes opposite sides of the ship with a partner.</param>
/// <param name="Crossbeam">The part that holds a beam to its partner across the ship.</param>
/// <param name="OnSuccess">The phase that follows when the part succeeds; left out, this phase starts again.</param>
/// <param name="OnMiss">The phase that follows when the part ends without success; left out, this phase starts again.</param>
public sealed record EnemyPhase(
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("standoff")] StandoffPart? Standoff = null,
    [property: JsonPropertyName("runIn")] RunInPart? RunIn = null,
    [property: JsonPropertyName("breakAway")] BreakAwayPart? BreakAway = null,
    [property: JsonPropertyName("regroup")] RegroupPart? Regroup = null,
    [property: JsonPropertyName("flank")] FlankPart? Flank = null,
    [property: JsonPropertyName("hold")] HoldPart? Hold = null,
    [property: JsonPropertyName("signal")] SignalPart? Signal = null,
    [property: JsonPropertyName("rush")] RushPart? Rush = null,
    [property: JsonPropertyName("retreat")] RetreatPart? Retreat = null,
    [property: JsonPropertyName("bombard")] BombardPart? Bombard = null,
    [property: JsonPropertyName("skirmish")] SkirmishPart? Skirmish = null,
    [property: JsonPropertyName("mend")] MendPart? Mend = null,
    [property: JsonPropertyName("lay")] LayPart? Lay = null,
    [property: JsonPropertyName("sides")] SidesPart? Sides = null,
    [property: JsonPropertyName("crossbeam")] CrossbeamPart? Crossbeam = null,
    [property: JsonPropertyName("onSuccess")] string? OnSuccess = null,
    [property: JsonPropertyName("onMiss")] string? OnMiss = null)
{
    /// <summary>The part it uses; null only for a phase the data checks would refuse, which then flies without input.</summary>
    [JsonIgnore]
    public IPhasePart? Part => Standoff ?? RunIn ?? BreakAway ?? Regroup ?? Flank ?? Hold ?? Signal ?? Rush ?? Retreat ?? Bombard ?? Skirmish ?? Mend ?? Lay ?? Sides ?? (IPhasePart?)Crossbeam;

    /// <summary>True for a part that may fire the gun, so the enemy needs one.</summary>
    [JsonIgnore]
    public bool UsesGun => Standoff is not null || RunIn is not null;

    /// <summary>True for a part that fires the mortar, so the enemy needs one.</summary>
    [JsonIgnore]
    public bool UsesMortar => Bombard is not null;

    /// <summary>True for a part that fires the launcher, so the enemy needs one.</summary>
    [JsonIgnore]
    public bool UsesLauncher => Skirmish is not null;

    /// <summary>True for a part that lays mines, so the enemy needs a layer.</summary>
    [JsonIgnore]
    public bool UsesLayer => Lay is not null;

    /// <summary>True for a part flown with a partner of the same kind (<see cref="Crossbeams"/>).</summary>
    [JsonIgnore]
    public bool FliesInPairs => Sides is not null || Crossbeam is not null;

    /// <param name="name">How error messages name this entry, such as "phases[0]".</param>
    /// <param name="phases">All phases of the enemy, which the following phases must be among.</param>
    internal string? Error(string name, IReadOnlyList<EnemyPhase> phases)
    {
        return DataChecks.Text($"{name}.name", Name)
            ?? PartError(name)
            ?? FollowingError($"{name}.onSuccess", OnSuccess, phases)
            ?? FollowingError($"{name}.onMiss", OnMiss, phases);
    }

    private string? PartError(string name)
    {
        NamedPart[] parts =
        [
            new("standoff", Standoff),
            new("runIn", RunIn),
            new("breakAway", BreakAway),
            new("regroup", Regroup),
            new("flank", Flank),
            new("hold", Hold),
            new("signal", Signal),
            new("rush", Rush),
            new("retreat", Retreat),
            new("bombard", Bombard),
            new("skirmish", Skirmish),
            new("mend", Mend),
            new("lay", Lay),
            new("sides", Sides),
            new("crossbeam", Crossbeam),
        ];
        var used = parts.Where(entry => entry.Part is not null).ToList();
        if (used.Count != 1)
        {
            return $"'{name}' must have one part: {string.Join(", ", parts.Select(entry => $"'{entry.Key}'"))}.";
        }

        return used[0].Part!.Error($"{name}.{used[0].Key}");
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

    /// <summary>A part with its name in the data, for the error messages.</summary>
    private sealed record NamedPart(string Key, IPhasePart? Part);
}

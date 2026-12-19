using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One kind of enemy ship, an entry of the "enemies" list of game/data/enemies.json (decisions 0011, 0013, 0014, 0041): it
/// flies with the player's flight model on its own values, has a hull outline and hull points, one behavior
/// (<see cref="Phases"/>, or the older <see cref="Passes"/>, <see cref="Standoff"/> or <see cref="Raid"/>), a fixed forward gun for the behaviors that
/// shoot, and may have a shield over its nose and self-repair. Shots, blasts and bumps meet its hull outline.
/// </summary>
/// <param name="Id">How game/data/fights.json names it, such as "pirate".</param>
/// <param name="Name">How the pause marks name it.</param>
/// <param name="Hull">The hull outline (x, y corners, nose along +X): drawn, hit, and its shape against the wall and asteroids.</param>
/// <param name="HullPoints">Hull points; it breaks up when they are gone.</param>
/// <param name="Flight">Its engines, speed limit, turn rate and flight assist; it has no afterburner.</param>
/// <param name="Gun">Its gun, fixed along the nose; left out for a <paramref name="Raid"/>, needed for every other behavior.</param>
/// <param name="Phases">Named phases, each with one behavior part (<see cref="PhaseRunner"/>); the first starts the fight.</param>
/// <param name="Passes">The older form of attack passes (<see cref="PassBehavior"/>); enemies use phases instead.</param>
/// <param name="Standoff">The older form of a stand-off (<see cref="StandoffBehavior"/>); enemies use a phase instead.</param>
/// <param name="Raid">Hit and run: rushing in to strike the ship at point-blank range, then retreating.</param>
/// <param name="FrontShield">A shield on the front of its hull; left out, none.</param>
/// <param name="Repair">Self-repair after some time without a hit; left out, none.</param>
/// <param name="Mass">Its mass as a share of the ship's, for a bump; left out, a practice drone's (arena.json's droneKnock.mass).</param>
/// <param name="Cost">What one of them takes from a random fight's budget (<see cref="RandomFight"/>); left out, no random fight brings it.</param>
public sealed record EnemyKind(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("hull"), JsonRequired] IReadOnlyList<HullPoint> Hull,
    [property: JsonPropertyName("hullPoints"), JsonRequired] double HullPoints,
    [property: JsonPropertyName("flight"), JsonRequired] FlightParameters Flight,
    [property: JsonPropertyName("gun")] GunParameters? Gun = null,
    [property: JsonPropertyName("phases")] IReadOnlyList<EnemyPhase>? Phases = null,
    [property: JsonPropertyName("passes")] PassBehavior? Passes = null,
    [property: JsonPropertyName("standoff")] StandoffBehavior? Standoff = null,
    [property: JsonPropertyName("raid")] RaidBehavior? Raid = null,
    [property: JsonPropertyName("frontShield")] FrontShieldParameters? FrontShield = null,
    [property: JsonPropertyName("repair")] RepairParameters? Repair = null,
    [property: JsonPropertyName("mass")] double? Mass = null,
    [property: JsonPropertyName("cost")] double? Cost = null)
{
    /// <summary>The hull outline in ship coordinates (nose along +X).</summary>
    [JsonIgnore]
    public Polygon HullShape => HullPoint.Outline(Hull);

    /// <summary>How it flies and when it may fire; null only for a kind the data checks would refuse, which then sits still.</summary>
    [JsonIgnore]
    public IEnemyBehavior? Behavior => Phases is { Count: > 0 } phases ? new PhaseRunner(phases) : Standoff ?? Raid ?? (IEnemyBehavior?)Passes;

    /// <summary>True for a kind that gathers with its mates (<see cref="Swarm"/>), so its goals need not keep off them.</summary>
    [JsonIgnore]
    public bool FliesInSwarm => Passes is not null || (Phases?.Any(phase => phase.Regroup is not null) ?? false);

    /// <summary>The speed a lead point is worked out for (<see cref="EnemyPilot.LeadPoint"/>): its rounds', or without a gun its own top speed, for a rush.</summary>
    [JsonIgnore]
    public double LeadSpeed => Gun?.RoundSpeed ?? Flight.MaxSpeed;

    /// <summary>Pixels of the dashed line along its nose while it signals: its gun's aim line, or a raid's rush range; null for the short one.</summary>
    [JsonIgnore]
    public double? AimLine => Gun?.AimLine ?? Raid?.RushRange ?? Phases?.Select(phase => phase.Signal?.AimLine).FirstOrDefault(line => line is not null);

    /// <summary>Pixels of the ring its strike flashes (<see cref="RushPart.StrikeRadius"/> of its first rush); null for a kind that does not strike.</summary>
    [JsonIgnore]
    public double? StrikeRadius => Raid?.StrikeRadius ?? Phases?.Select(phase => phase.Rush?.StrikeRadius).FirstOrDefault(radius => radius is not null);

    /// <param name="name">How error messages name this entry, such as "enemies[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? HullPoint.OutlineError($"{name}.hull", Hull)
            ?? DataChecks.Positive($"{name}.hullPoints", HullPoints)
            ?? (Flight is null ? DataChecks.Missing($"{name}.flight") : Flight.Error($"{name}.flight"))
            ?? Gun?.Error($"{name}.gun")
            ?? BehaviorError(name)
            ?? FrontShield?.Error($"{name}.frontShield")
            ?? Repair?.Error($"{name}.repair")
            ?? (Mass is { } mass ? DataChecks.Positive($"{name}.mass", mass) : null)
            ?? (Cost is { } cost ? DataChecks.Positive($"{name}.cost", cost) : null);
    }

    private string? BehaviorError(string name)
    {
        object?[] behaviors = [Phases, Passes, Standoff, Raid];
        if (behaviors.Count(behavior => behavior is not null) != 1)
        {
            return $"'{name}' must have one behavior, 'phases', 'passes', 'standoff' or 'raid'.";
        }

        return PhasesError($"{name}.phases") ?? GunError($"{name}.gun") ?? Passes?.Error($"{name}.passes") ?? Standoff?.Error($"{name}.standoff") ?? Raid?.Error($"{name}.raid");
    }

    /// <summary>A gun is needed when a phase fires it, and would only mislead when none does.</summary>
    private string? GunError(string name)
    {
        var usesGun = Phases?.Any(phase => phase.UsesGun) ?? Raid is null;
        if (usesGun == Gun is not null)
        {
            return null;
        }

        return usesGun ? DataChecks.Missing(name) : $"'{name}' must be left out: no phase fires it.";
    }

    private string? PhasesError(string name)
    {
        if (Phases is null)
        {
            return null;
        }

        if (Phases.Count == 0)
        {
            return $"'{name}' must be a list of at least one phase.";
        }

        var error = DataChecks.Entries(name, Phases, (phase, entry) => phase.Error(entry, Phases));
        if (error is not null)
        {
            return error;
        }

        var repeated = Phases.GroupBy(phase => phase.Name).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"'{name}' has more than one phase named '{repeated.Key}'.";
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One kind of enemy ship, a file of game/data/enemies (decisions 0011, 0013, 0014, 0041, 0050): it
/// flies with the player's flight model on its own values through its phases, has a hull outline and hull points, a
/// fixed forward gun when a phase shoots, a mortar when one shells the ship, a launcher when one sends missiles, a mine layer when one lays mines or a thrower when one throws a branch, and may have a shield over its nose, self-repair and a cloak. Shots, blasts and bumps
/// meet its hull outline.
/// </summary>
/// <param name="Id">How game/data/fights.json names it, such as "pirate".</param>
/// <param name="Name">How the pause marks name it.</param>
/// <param name="Hull">The hull outline (x, y corners, nose along +X): drawn, hit, and its shape against the wall and asteroids.</param>
/// <param name="HullPoints">Hull points; it breaks up when they are gone.</param>
/// <param name="Flight">Its engines, speed limit, turn rate and flight assist; it has no afterburner.</param>
/// <param name="Phases">Named phases, at least one, each with one behavior part (<see cref="PhaseRunner"/>); the first starts the fight.</param>
/// <param name="Gun">Its gun, fixed along the nose; needed when a phase fires it (<see cref="EnemyPhase.UsesGun"/>), else left out.</param>
/// <param name="FrontShield">A shield on the front of its hull; left out, none.</param>
/// <param name="Repair">Self-repair after some time without a hit, and how much of its damage a mender can restore; needed when a phase mends (<see cref="EnemyPhase.Mend"/>), which counts the time since a hit; left out, none.</param>
/// <param name="Mass">Its mass as a share of the ship's, for a bump; left out, a practice drone's (the arena's droneKnock.mass).</param>
/// <param name="Cost">What one of them takes from a random fight's budget (<see cref="RandomFight"/>); left out, no random fight brings it.</param>
/// <param name="AimLead">How much of the ship's motion it aims ahead for, with its gun and in a rush, 0 to 1 (<see cref="EnemyPilot.MeetingPoint"/>): 1 meets a ship that flies straight on, 0 aims at where the ship is; left out, 1.</param>
/// <param name="Levels">The values that differ at a difficulty level, by the level's name (<see cref="EnemyLevels"/>); left out, it fights the same at every level.</param>
/// <param name="Mortar">Its mortar; needed when a phase fires it (<see cref="EnemyPhase.UsesMortar"/>), else left out.</param>
/// <param name="Launcher">Its missile launcher; needed when a phase fires it (<see cref="EnemyPhase.UsesLauncher"/>), else left out.</param>
/// <param name="Layer">Its mine layer; needed when a phase fires it (<see cref="EnemyPhase.UsesLayer"/>), else left out.</param>
/// <param name="Thrower">Its thrower, along the nose; needed when a phase fires it (<see cref="EnemyPhase.UsesThrower"/>), else left out. No enemy has more than one of gun, mortar, launcher, layer and thrower: it has one firing cycle.</param>
/// <param name="Cloak">A cloak that hides it between attacks; needed when a phase strikes out of one (<see cref="EnemyPhase.Ambush"/>); left out, none.</param>
/// <param name="GravityShare">How much of a planet's pull it feels, 0 to 1 (decision 0071); left out, all of it. In every arena of the game it must be at most half its engine, so it can always climb out.</param>
/// <param name="TurnWait">In a mixed fight, the longest it holds an attack back while an enemy of another kind attacks, seconds (<see cref="TurnState"/>, decision 0076); left out, 0: it does not wait.</param>
/// <param name="AvoidsMines">True when it steers around the ship's armed mines, but not on the way of an attack (<see cref="MineWatch"/>, decision 0078); left out, it does not see them.</param>
public sealed record EnemyKind(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("hull"), JsonRequired] IReadOnlyList<HullPoint> Hull,
    [property: JsonPropertyName("hullPoints"), JsonRequired] double HullPoints,
    [property: JsonPropertyName("flight"), JsonRequired] FlightParameters Flight,
    [property: JsonPropertyName("phases"), JsonRequired] IReadOnlyList<EnemyPhase> Phases,
    [property: JsonPropertyName("gun")] GunParameters? Gun = null,
    [property: JsonPropertyName("frontShield")] FrontShieldParameters? FrontShield = null,
    [property: JsonPropertyName("repair")] RepairParameters? Repair = null,
    [property: JsonPropertyName("mass")] double? Mass = null,
    [property: JsonPropertyName("cost")] double? Cost = null,
    [property: JsonPropertyName("aimLead")] double AimLead = 1,
    [property: JsonPropertyName("levels")] IReadOnlyDictionary<string, JsonElement>? Levels = null,
    [property: JsonPropertyName("mortar")] MortarParameters? Mortar = null,
    [property: JsonPropertyName("launcher")] LauncherParameters? Launcher = null,
    [property: JsonPropertyName("layer")] LayerParameters? Layer = null,
    [property: JsonPropertyName("thrower")] ThrowerParameters? Thrower = null,
    [property: JsonPropertyName("cloak")] CloakParameters? Cloak = null,
    [property: JsonPropertyName("gravityShare")] double GravityShare = 1,
    [property: JsonPropertyName("turnWait")] double TurnWait = 0,
    [property: JsonPropertyName("avoidsMines")] bool AvoidsMines = false)
{
    /// <summary>The hull outline in ship coordinates (nose along +X).</summary>
    [JsonIgnore]
    public Polygon HullShape => HullPoint.Outline(Hull);

    /// <summary>How it flies and when it may fire: its phases, run in order.</summary>
    [JsonIgnore]
    public PhaseRunner Behavior => new(Phases);

    /// <summary>The timing of the weapon that warns before it fires, its gun, its mortar, its launcher, its mine layer or its thrower; null for a kind with none.</summary>
    [JsonIgnore]
    public IFiringCycle? FiringCycle => Gun ?? Mortar ?? Launcher ?? Layer ?? (IFiringCycle?)Thrower;

    /// <summary>True for a kind whose weapon fires to any side, so its glow lies on its hull and has no line; false for a gun, a thrower and a rush, which go where the nose points.</summary>
    [JsonIgnore]
    public bool FiresToAnySide => Mortar is not null || Launcher is not null || Layer is not null;

    /// <summary>True for a kind that gathers with its mates (<see cref="Swarm"/>), so its goals need not keep off them.</summary>
    [JsonIgnore]
    public bool FliesInSwarm => Phases.Any(phase => phase.Regroup is not null);

    /// <summary>The speed a lead point is worked out for (<see cref="EnemyPilot.LeadPoint"/>): its rounds', or without a gun its own top speed.</summary>
    [JsonIgnore]
    public double LeadSpeed => Gun?.RoundSpeed ?? Flight.MaxSpeed;

    /// <summary>Pixels of the dashed line along its nose while it warns of an attack: its gun's, as far as its thrower's branch flies, or its first signal's (<see cref="SignalPart.AimLine"/>); null for the short one.</summary>
    [JsonIgnore]
    public double? AimLine => Gun?.AimLine ?? Thrower?.Reach ?? Phases.Select(phase => phase.Signal?.AimLine).FirstOrDefault(line => line is not null);

    /// <summary>Pixels of the ring its strike flashes (<see cref="RushPart.StrikeRadius"/> of its first rush); null for a kind that does not strike.</summary>
    [JsonIgnore]
    public double? StrikeRadius => Phases.Select(phase => phase.Rush?.StrikeRadius).FirstOrDefault(radius => radius is not null);

    /// <param name="prefix">How error messages name this object, such as "levels.hard", or empty for the enemy's own file.</param>
    internal string? Error(string prefix)
    {
        return DataChecks.Text(DataChecks.Name(prefix, "id"), Id)
            ?? DataChecks.Text(DataChecks.Name(prefix, "name"), Name)
            ?? HullPoint.OutlineError(DataChecks.Name(prefix, "hull"), Hull)
            ?? DataChecks.Positive(DataChecks.Name(prefix, "hullPoints"), HullPoints)
            ?? (Flight is null ? DataChecks.Missing(DataChecks.Name(prefix, "flight")) : Flight.Error(DataChecks.Name(prefix, "flight")))
            ?? Gun?.Error(DataChecks.Name(prefix, "gun"))
            ?? PhasesError(DataChecks.Name(prefix, "phases"))
            ?? WeaponError(DataChecks.Name(prefix, "gun"), Gun is not null, phase => phase.UsesGun)
            ?? Mortar?.Error(DataChecks.Name(prefix, "mortar"))
            ?? WeaponError(DataChecks.Name(prefix, "mortar"), Mortar is not null, phase => phase.UsesMortar)
            ?? Launcher?.Error(DataChecks.Name(prefix, "launcher"))
            ?? WeaponError(DataChecks.Name(prefix, "launcher"), Launcher is not null, phase => phase.UsesLauncher)
            ?? Layer?.Error(DataChecks.Name(prefix, "layer"))
            ?? WeaponError(DataChecks.Name(prefix, "layer"), Layer is not null, phase => phase.UsesLayer)
            ?? Thrower?.Error(DataChecks.Name(prefix, "thrower"))
            ?? WeaponError(DataChecks.Name(prefix, "thrower"), Thrower is not null, phase => phase.UsesThrower)
            ?? OneWeaponError(prefix)
            ?? FrontShield?.Error(DataChecks.Name(prefix, "frontShield"))
            ?? RepairError(DataChecks.Name(prefix, "repair"))
            ?? CloakError(DataChecks.Name(prefix, "cloak"))
            ?? (Mass is { } mass ? DataChecks.Positive(DataChecks.Name(prefix, "mass"), mass) : null)
            ?? (Cost is { } cost ? DataChecks.Positive(DataChecks.Name(prefix, "cost"), cost) : null)
            ?? DataChecks.Fraction(DataChecks.Name(prefix, "aimLead"), AimLead)
            ?? DataChecks.Fraction(DataChecks.Name(prefix, "gravityShare"), GravityShare)
            ?? DataChecks.NonNegative(DataChecks.Name(prefix, "turnWait"), TurnWait)
            ?? EnemyLevels.Error(this);
    }

    private string? PhasesError(string name)
    {
        // "phases": null passes JsonRequired, so it can be null here despite its type.
        if (Phases is null || Phases.Count == 0)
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

    private string? RepairError(string name)
    {
        return Repair is null && Phases.Any(phase => phase.Mend is not null) ? DataChecks.Missing(name) : Repair?.Error(name);
    }

    private string? CloakError(string name)
    {
        return Cloak is null && Phases.Any(phase => phase.Ambush is not null) ? DataChecks.Missing(name) : Cloak?.Error(name, Flight.MaxSpeed);
    }

    private string? OneWeaponError(string prefix)
    {
        IFiringCycle?[] weapons = [Gun, Mortar, Launcher, Layer, Thrower];
        string[] keys = ["gun", "mortar", "launcher", "layer", "thrower"];
        return weapons.Count(weapon => weapon is not null) > 1
            ? $"only one of {string.Join(", ", keys.Select(key => $"'{DataChecks.Name(prefix, key)}'"))} may be given."
            : null;
    }

    /// <summary>A gun, a mortar, a launcher, a layer or a thrower is needed when a phase fires it, and would only mislead when none does.</summary>
    private string? WeaponError(string name, bool hasWeapon, Func<EnemyPhase, bool> fires)
    {
        var isFired = Phases.Any(fires);
        if (isFired == hasWeapon)
        {
            return null;
        }

        return isFired ? DataChecks.Missing(name) : $"'{name}' must be left out: no phase fires it.";
    }
}

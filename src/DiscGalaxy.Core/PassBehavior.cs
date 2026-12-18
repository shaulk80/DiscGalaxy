using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Attack passes in a swarm, as a whole behavior: the form the pirate fighter had before it moved to phases
/// (<see cref="RunInPart"/>, <see cref="BreakAwayPart"/>, <see cref="RegroupPart"/>, <see cref="FlankPart"/>, decision
/// 0041). No enemy uses it; it stays for the side-by-side test of the two until the old behaviors are deleted (M9 task 3).
/// It attacks in passes (<see cref="PassCycle"/>): run in at the player's ship with the nose on a lead point and fire
/// one burst, break away past the ship, regroup behind the ship with the rest of its swarm (the enemies of its kind),
/// swing out to its own bearing around the ship, run in again. On the way it steers around asteroids, flies through other
/// enemies and slides aside from its mates (<see cref="Steering"/>).
/// </summary>
/// <param name="FireCone">Radians the lead point may be off the nose for a wind-up to start (half the cone); only in a run-in.</param>
/// <param name="PassDistance">Pixels from the ship to the bearings the run-ins start from.</param>
/// <param name="BreakDistance">A run-in breaks off nearer than this, or after its burst; the break-away ends past the ship, this far from it.</param>
/// <param name="RegroupDistance">Pixels behind the ship (against its nose) to the point the swarm gathers at.</param>
/// <param name="ArriveRadius">A point counts as reached within this; the swarm is gathered when all are this near the gathering point.</param>
/// <param name="Spacing">Within this many pixels of another enemy of its kind, its swarm, it slides sideways off it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids, and from the ship when not running in; its goals keep it from other kinds of enemy too.</param>
/// <param name="PhaseSeconds">The longest a swing-out, run-in or break-away lasts, and how long the swarm waits at the gathering point for its last one.</param>
public sealed record PassBehavior(
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("passDistance"), JsonRequired] double PassDistance,
    [property: JsonPropertyName("breakDistance"), JsonRequired] double BreakDistance,
    [property: JsonPropertyName("regroupDistance"), JsonRequired] double RegroupDistance,
    [property: JsonPropertyName("arriveRadius"), JsonRequired] double ArriveRadius,
    [property: JsonPropertyName("spacing"), JsonRequired] double Spacing,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("phaseSeconds"), JsonRequired] double PhaseSeconds) : IEnemyBehavior
{
    public Enemy Advanced(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy with { Pass = PassCycle.Next(enemy, this, around, deltaSeconds) };
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var goal = PassCycle.Goal(enemy, this, around);
        return enemy.Pass.Phase switch
        {
            PassPhase.RunIn => PassPilot.FlyTo(enemy, goal, EnemyPilot.Obstacles(enemy, around), Clearance, Spacing, around, deltaSeconds),
            PassPhase.Regroup => PassPilot.GatherAt(enemy, goal, ArriveRadius, Clearance, Spacing, around, deltaSeconds),
            _ => PassPilot.FlyTo(enemy, goal, PassPilot.ShipAndAsteroids(enemy, around), Clearance, Spacing, around, deltaSeconds),
        };
    }

    /// <summary>Only in a run-in, with the ship in range and the lead point within the fire cone.</summary>
    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return enemy.Pass.Phase == PassPhase.RunIn && EnemyPilot.Aims(enemy, ship, FireCone);
    }

    /// <param name="name">How error messages name this object, such as "enemies[0].passes".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.Positive($"{name}.passDistance", PassDistance)
            ?? DataChecks.Positive($"{name}.breakDistance", BreakDistance)
            ?? DataChecks.Positive($"{name}.regroupDistance", RegroupDistance)
            ?? DataChecks.Positive($"{name}.arriveRadius", ArriveRadius)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.phaseSeconds", PhaseSeconds);
    }
}

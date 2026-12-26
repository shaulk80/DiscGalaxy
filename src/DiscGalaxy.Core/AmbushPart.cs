using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Striking out of a cloak: the "ambush" part of a phase in game/data/enemies (the Skarn stalker, decision 0059). While its
/// cloak (<see cref="EnemyKind.Cloak"/>) recovers, the enemy circles the ship at a distance, in plain sight. Near enough to
/// the ship it cloaks, circles close round it for a while and winds its gun up on whatever side it then is, which uncloaks
/// it. When the cloak runs out or a hit breaks it before that, it attacks from where it is. It fires one burst for each
/// time it cloaked, and never at an asteroid in the way (<see cref="AmbushPilot"/>). The phase starts again each time it
/// cloaks, and never ends otherwise.
/// </summary>
/// <param name="Distance">Pixels from the ship it circles at while its cloak recovers.</param>
/// <param name="CloakRange">It cloaks only within this many pixels of the ship; above <paramref name="Distance"/>.</param>
/// <param name="StalkSeconds">The shortest it stays cloaked before it strikes, so the pilot has a moment to look for it.</param>
/// <param name="StrikeDistance">Pixels from the ship within which it strikes out of the cloak.</param>
/// <param name="Lead">Radians round the ship that the point it flies to lies ahead of it.</param>
/// <param name="FireCone">Radians the point it aims at may be off the nose for a wind-up to start (half the cone).</param>
/// <param name="Steady">Seconds before the burst from which on it no longer turns, so the pilot can leave the line that warns of it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
/// <param name="Spacing">Pixels between its center and that of another of its kind below which it flies aside, so two do not fly as one; left out, it does not.</param>
public sealed record AmbushPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("cloakRange"), JsonRequired] double CloakRange,
    [property: JsonPropertyName("stalkSeconds"), JsonRequired] double StalkSeconds,
    [property: JsonPropertyName("strikeDistance"), JsonRequired] double StrikeDistance,
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("fireCone"), JsonRequired] double FireCone,
    [property: JsonPropertyName("steady"), JsonRequired] double Steady,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("spacing")] double Spacing = 0) : IPhasePart
{
    /// <summary>Notes too whether an asteroid lies between it and the ship, so it holds its fire.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, HoldsBack = around.Arena.Blocks(enemy.Position, around.Ship.Position) };
    }

    /// <summary>A success once it is cloaked again after its burst: the next ambush begins.</summary>
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return enemy.IsCloaked && enemy.Phase.Fired ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return AmbushPilot.Steer(enemy, this, around, deltaSeconds);
    }

    /// <summary>Cloaked, only near the ship and after its stalk; uncloaked, only while an attack is due, from anywhere in range.</summary>
    public bool MayFire(Enemy enemy, ShipState ship)
    {
        if (enemy.Phase.Fired || enemy.Phase.HoldsBack || !EnemyPilot.Aims(enemy, ship, FireCone))
        {
            return false;
        }

        return enemy.IsCloaked ? IsInPlace(enemy, ship) : IsDue(enemy);
    }

    public bool MayCloak(Enemy enemy, Surroundings around)
    {
        return (around.Ship.Position - enemy.Position).Length <= CloakRange;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.Positive($"{name}.cloakRange", CloakRange)
            ?? (CloakRange > Distance ? null : $"'{name}.cloakRange' must be above 'distance'.")
            ?? DataChecks.NonNegative($"{name}.stalkSeconds", StalkSeconds)
            ?? DataChecks.Positive($"{name}.strikeDistance", StrikeDistance)
            ?? Circling.LeadError($"{name}.lead", Lead)
            ?? DataChecks.Positive($"{name}.fireCone", FireCone)
            ?? DataChecks.NonNegative($"{name}.steady", Steady)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing);
    }

    /// <summary>True when the cloak ran out or broke and the burst is still to come.</summary>
    internal static bool IsDue(Enemy enemy)
    {
        return enemy.Cloak is { On: false, Recovery: > 0 } && !enemy.Phase.Fired;
    }

    /// <summary>True when it has stalked the ship long enough and is near enough to strike.</summary>
    internal bool IsInPlace(Enemy enemy, ShipState ship)
    {
        return enemy.Kind.Cloak is { } cloak
            && enemy.Cloak.SecondsSinceChange(cloak) >= StalkSeconds
            && (enemy.Position - ship.Position).Length <= StrikeDistance;
    }
}

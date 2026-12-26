using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Circling the ship and leaving mines behind: the "lay" part of a phase in game/data/enemies (the Choir minelayer,
/// decision 0056). The enemy circles the ship at full thrust (<see cref="Circling"/>), also while it winds up and lays,
/// so a string of mines lies along its path. Its layer (<see cref="EnemyKind.Layer"/>) winds up whenever the ship is
/// within its range and its mines out leave room for a whole string under the cap. The part never ends by itself.
/// </summary>
/// <param name="Distance">Pixels from the ship it circles at.</param>
/// <param name="Lead">Radians round the ship that the point it flies to lies ahead of it.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
/// <param name="Spacing">Pixels between its center and that of another of its kind below which it flies aside, so two do not fly as one; left out, it does not.</param>
public sealed record LayPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("spacing")] double Spacing = 0) : IPhasePart
{
    /// <summary>Notes too whether its mines out leave no room for another string.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var full = enemy.Kind.Layer is { } layer && !layer.HasRoom(HostileMineField.Out(around.HostileMines, around.Self));
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, HoldsBack = full };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return Circling.Steer(enemy, Distance, Lead, Clearance, Spacing, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return !enemy.Phase.HoldsBack && (enemy.Kind.Layer?.Reaches((ship.Position - enemy.Position).Length) ?? false);
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? Circling.LeadError($"{name}.lead", Lead)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.NonNegative($"{name}.spacing", Spacing);
    }
}

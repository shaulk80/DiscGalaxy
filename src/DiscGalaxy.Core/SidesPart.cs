using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Taking opposite sides of the ship in a pair: the "sides" part of a phase in game/data/enemies (the Choir cantor,
/// decision 0057). The enemy finds a partner of its kind (<see cref="Crossbeams.PartnerOf"/>), flies to its side of the ship
/// (<see cref="Siding"/>) and keeps pace with it, its gun silent. The part succeeds once the two have the ship between them
/// and have rested; it misses as soon as it has no partner.
/// </summary>
/// <param name="Distance">Pixels from the ship to its place.</param>
/// <param name="Tolerance">Pixels the line between the two may pass the ship by, and each may be off its distance, to be in place.</param>
/// <param name="Sweep">Radians a second the pair turns round the ship.</param>
/// <param name="RestSeconds">The shortest it lasts, so there is a pause between two beams.</param>
/// <param name="Clearance">Pixels it keeps from asteroids, the wall and the ship.</param>
public sealed record SidesPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("tolerance"), JsonRequired] double Tolerance,
    [property: JsonPropertyName("sweep"), JsonRequired] double Sweep,
    [property: JsonPropertyName("restSeconds"), JsonRequired] double RestSeconds,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IPhasePart
{
    /// <summary>Notes too who its partner is.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, Partner = Crossbeams.PartnerOf(enemy, around) };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        if (enemy.Phase.Partner is not { } partner)
        {
            return PhaseOutcome.Miss;
        }

        var ready = enemy.Phase.Seconds >= RestSeconds && Siding.InPlace(partner, Distance, Tolerance, around);
        return ready ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase.Partner is { } partner ? Siding.Steer(enemy, partner, Distance, 1, Sweep, Clearance, around, deltaSeconds) : ShipInput.None;
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.Positive($"{name}.tolerance", Tolerance)
            ?? DataChecks.NonNegative($"{name}.sweep", Sweep)
            ?? DataChecks.NonNegative($"{name}.restSeconds", RestSeconds)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
    }
}

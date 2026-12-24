using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Holding a beam between two enemies with the ship between them: the "crossbeam" part of a phase in game/data/enemies
/// (the Choir cantor, decision 0057). A thin line warns first, then the beam burns whatever part of the ship touches it
/// (<see cref="CrossbeamFire"/>). The two stay on their sides of the ship (<see cref="Siding"/>) but follow it with less than its
/// speed, so a ship that moves gets out and has to stay out. The part succeeds when the burn is over and misses as soon as the partner is gone.
/// </summary>
/// <param name="Distance">Pixels from the ship to its place.</param>
/// <param name="Follow">The share of the ship's velocity the pair matches, 0 to 1.</param>
/// <param name="Sweep">Radians a second the pair turns round the ship.</param>
/// <param name="Clearance">Pixels it keeps from asteroids, the wall and the ship.</param>
/// <param name="WarnSeconds">Seconds the thin line warns before the beam burns.</param>
/// <param name="BurnSeconds">Seconds the beam burns.</param>
/// <param name="DamagePerSecond">Damage a second to a ship that touches it.</param>
/// <param name="Width">Pixels across the beam.</param>
/// <param name="Sound">The id in game/data/sounds.json of the loop that sounds while it burns.</param>
/// <param name="WindUpSound">The id of the sound of the warning; left out, that of a gun of the enemy's weight.</param>
public sealed record CrossbeamPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("follow"), JsonRequired] double Follow,
    [property: JsonPropertyName("sweep"), JsonRequired] double Sweep,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("warnSeconds"), JsonRequired] double WarnSeconds,
    [property: JsonPropertyName("burnSeconds"), JsonRequired] double BurnSeconds,
    [property: JsonPropertyName("damagePerSecond"), JsonRequired] double DamagePerSecond,
    [property: JsonPropertyName("width"), JsonRequired] double Width,
    [property: JsonPropertyName("sound"), JsonRequired] string Sound,
    [property: JsonPropertyName("windUpSound")] string? WindUpSound = null) : IPhasePart
{
    /// <summary>How far the warning has come, 0 to 1.</summary>
    public double Warned(PhaseState phase)
    {
        return Math.Clamp(phase.Seconds / WarnSeconds, 0, 1);
    }

    /// <summary>Notes too who its partner is.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, Partner = Crossbeams.PartnerOf(enemy, around) };
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        if (enemy.Phase.Partner is null)
        {
            return PhaseOutcome.Miss;
        }

        return enemy.Phase.Seconds >= WarnSeconds + BurnSeconds ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Phase.Partner is { } partner ? Siding.Steer(enemy, partner, Distance, Follow, Sweep, Clearance, around, deltaSeconds) : ShipInput.None;
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public double Glow(PhaseState phase)
    {
        return Warned(phase);
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.Fraction($"{name}.follow", Follow)
            ?? DataChecks.NonNegative($"{name}.sweep", Sweep)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.warnSeconds", WarnSeconds)
            ?? DataChecks.Positive($"{name}.burnSeconds", BurnSeconds)
            ?? DataChecks.Positive($"{name}.damagePerSecond", DamagePerSecond)
            ?? DataChecks.Positive($"{name}.width", Width)
            ?? DataChecks.Text($"{name}.sound", Sound)
            ?? (WindUpSound is null ? null : DataChecks.Text($"{name}.windUpSound", WindUpSound));
    }
}

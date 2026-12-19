using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Rushing in to strike: the "rush" part of a phase in game/data/enemies.json (the Rustborn raider). The enemy flies at
/// the ship at full thrust (<see cref="RaidPilot.Rush"/>), its nose glowing and its gun silent, and discharges once the
/// ship's hull is near enough (<see cref="Enemy.Strike"/>). The strike is the rush's success and ends it at once. It
/// misses when the ship falls behind its nose, when it has lost ground on the ship for a while, or when its time is up.
/// </summary>
/// <param name="MaxSeconds">The longest the rush lasts, a safety cap: it ends sooner when it misses or loses ground.</param>
/// <param name="LoseSeconds">It ends once it has lost ground on the ship for this long without a break.</param>
/// <param name="StrikeRadius">Pixels from its center: it strikes once the ship's hull comes this near; the ring the strike flashes.</param>
/// <param name="StrikeDamage">Damage the strike does to the ship; the ship's shield takes it as it takes a round.</param>
/// <param name="Clearance">Pixels it keeps from asteroids.</param>
public sealed record RushPart(
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds,
    [property: JsonPropertyName("loseSeconds"), JsonRequired] double LoseSeconds,
    [property: JsonPropertyName("strikeRadius"), JsonRequired] double StrikeRadius,
    [property: JsonPropertyName("strikeDamage"), JsonRequired] double StrikeDamage,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IPhasePart
{
    /// <summary>Counts the time it loses ground too; that count starts over once the enemy gains again.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var losing = RaidPilot.ClosingSpeed(enemy, around.Ship) <= 0 ? enemy.Phase.LosingSeconds + deltaSeconds : 0;
        return enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds, LosingSeconds = losing };
    }

    /// <summary>Going or a miss; the success comes with the strike (<see cref="Enemy.Strike"/>).</summary>
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        var over = Passed(enemy, around.Ship.Position - enemy.Position)
            || enemy.Phase.LosingSeconds >= LoseSeconds
            || enemy.Phase.Seconds >= MaxSeconds;
        return over ? PhaseOutcome.Miss : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return RaidPilot.Rush(enemy, Clearance, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    /// <summary>Full: the signal's glow stays through the rush.</summary>
    public double Glow(PhaseState phase)
    {
        return 1;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.maxSeconds", MaxSeconds)
            ?? DataChecks.Positive($"{name}.loseSeconds", LoseSeconds)
            ?? DataChecks.Positive($"{name}.strikeRadius", StrikeRadius)
            ?? DataChecks.Positive($"{name}.strikeDamage", StrikeDamage)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
    }

    /// <summary>True when the ship lies behind the enemy's nose, more than a right angle off it.</summary>
    private static bool Passed(Enemy enemy, Vec2 toShip)
    {
        return toShip.Dot(Vec2.FromAngle(enemy.Motion.Heading)) < 0;
    }
}

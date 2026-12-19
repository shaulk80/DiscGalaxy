using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Hit and run: the "raid" object of an enemy's entry in game/data/enemies.json (the Rustborn raider). It holds off
/// at <see cref="HoldDistance"/> from the ship, signals, rushes in and strikes the ship, then retreats to the hold
/// distance and starts again (<see cref="RaidCycle"/>, <see cref="RaidPilot"/>). A rush that does not strike ends in a
/// short regroup and a new signal, not a retreat, so the pressure stays on until it strikes. It has no gun: its attack is a
/// high-voltage strike at point-blank range in the rush (<see cref="Enemy.Strike"/>), and the signal is its warning.
/// Its top speed (its flight values) decides whether the ship can outrun it.
/// </summary>
/// <param name="HoldDistance">Pixels from the ship it holds off at, and retreats to after a rush.</param>
/// <param name="HoldSeconds">Seconds it holds before the next signal.</param>
/// <param name="RushRange">A signal starts only with the ship nearer than this; also the length of the signal's line.</param>
/// <param name="SignalSeconds">Seconds of the signal: glow and line, nose on the ship, before the rush.</param>
/// <param name="RunSeconds">The longest a retreat lasts.</param>
/// <param name="RushSeconds">The longest a rush lasts, a safety cap: a rush ends sooner when it misses or loses ground.</param>
/// <param name="LoseSeconds">A rush ends once it has lost ground on the ship for this long without a break.</param>
/// <param name="RegroupSeconds">Seconds it holds after a rush that did not strike, before the next signal.</param>
/// <param name="StrikeRadius">Pixels from its center: in a rush, it strikes once the ship's hull comes this near; the ring the strike flashes.</param>
/// <param name="StrikeDamage">Damage a strike does to the ship; the ship's shield takes it as it takes a round.</param>
/// <param name="Clearance">Pixels it keeps from asteroids, and from the ship when it is not rushing; its hold point keeps it from other enemies too.</param>
public sealed record RaidBehavior(
    [property: JsonPropertyName("holdDistance"), JsonRequired] double HoldDistance,
    [property: JsonPropertyName("holdSeconds"), JsonRequired] double HoldSeconds,
    [property: JsonPropertyName("rushRange"), JsonRequired] double RushRange,
    [property: JsonPropertyName("signalSeconds"), JsonRequired] double SignalSeconds,
    [property: JsonPropertyName("runSeconds"), JsonRequired] double RunSeconds,
    [property: JsonPropertyName("rushSeconds"), JsonRequired] double RushSeconds,
    [property: JsonPropertyName("loseSeconds"), JsonRequired] double LoseSeconds,
    [property: JsonPropertyName("regroupSeconds"), JsonRequired] double RegroupSeconds,
    [property: JsonPropertyName("strikeRadius"), JsonRequired] double StrikeRadius,
    [property: JsonPropertyName("strikeDamage"), JsonRequired] double StrikeDamage,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IEnemyBehavior
{
    public Enemy Advanced(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy with { Raid = RaidCycle.Next(enemy, this, around.Ship, deltaSeconds) };
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return enemy.Raid.Phase switch
        {
            RaidPhase.Signal => RaidPilot.Signal(enemy, around, deltaSeconds),
            RaidPhase.Rush => RaidPilot.Rush(enemy, Clearance, around, deltaSeconds),
            _ => RaidPilot.HoldAt(enemy, HoldDistance, Clearance, around, deltaSeconds),
        };
    }

    /// <summary>A raider has no gun.</summary>
    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    /// <summary>How far the signal has come, 0 to 1; full through the rush; 0 while it holds, regroups or retreats.</summary>
    public double SignalFraction(RaidState raid)
    {
        return raid.Phase switch
        {
            RaidPhase.Signal => Math.Clamp(raid.Seconds / SignalSeconds, 0, 1),
            RaidPhase.Rush => 1,
            _ => 0,
        };
    }

    /// <param name="name">How error messages name this object, such as "enemies[2].raid".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.holdDistance", HoldDistance)
            ?? DataChecks.NonNegative($"{name}.holdSeconds", HoldSeconds)
            ?? RushRangeError(name)
            ?? DataChecks.Positive($"{name}.signalSeconds", SignalSeconds)
            ?? DataChecks.Positive($"{name}.runSeconds", RunSeconds)
            ?? DataChecks.Positive($"{name}.rushSeconds", RushSeconds)
            ?? DataChecks.Positive($"{name}.loseSeconds", LoseSeconds)
            ?? DataChecks.NonNegative($"{name}.regroupSeconds", RegroupSeconds)
            ?? DataChecks.Positive($"{name}.strikeRadius", StrikeRadius)
            ?? DataChecks.Positive($"{name}.strikeDamage", StrikeDamage)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
    }

    private string? RushRangeError(string name)
    {
        if (double.IsFinite(RushRange) && RushRange > HoldDistance)
        {
            return null;
        }

        return $"'{name}.rushRange' must be above 'holdDistance'.";
    }
}

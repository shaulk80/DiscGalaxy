using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Waiting off the ship between attacks: the "hold" part of a phase in game/data/enemies.json (the Rustborn raider). The
/// enemy flies to the point <see cref="Distance"/> from the ship on its own side and keeps pace with the ship there,
/// nose on it, its gun silent (<see cref="RaidPilot.HoldAt"/>). It succeeds once it has waited and the ship is within
/// <see cref="ShipRange"/>; it never misses. With a <see cref="ShieldWait"/> it then goes on for a while as long as the
/// ship's shield is up, so the signal that follows waits for the shield to drop.
/// </summary>
/// <param name="Distance">Pixels from the ship it holds off at.</param>
/// <param name="WaitSeconds">The shortest the hold lasts.</param>
/// <param name="ShipRange">The hold goes on while the ship is farther than this.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its hold point keeps it from other enemies too.</param>
/// <param name="ShieldWait">How long it waits for the ship's shield to drop; left out, it does not look at the shield.</param>
public sealed record HoldPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("waitSeconds"), JsonRequired] double WaitSeconds,
    [property: JsonPropertyName("shipRange"), JsonRequired] double ShipRange,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("shieldWait")] ShieldWaitParameters? ShieldWait = null) : IPhasePart
{
    /// <summary>Counts too how long it has waited for the shield past its own end.</summary>
    public PhaseState Counted(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var phase = enemy.Phase with { Seconds = enemy.Phase.Seconds + deltaSeconds };
        return ShieldWait?.Counted(phase, IsOver(enemy, phase, around), around, deltaSeconds) ?? phase;
    }

    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return IsOver(enemy, enemy.Phase, around) && !enemy.Phase.HoldsBack ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return RaidPilot.HoldAt(enemy, Distance, Clearance, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.NonNegative($"{name}.waitSeconds", WaitSeconds)
            ?? ShipRangeError(name)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? ShieldWait?.Error($"{name}.shieldWait");
    }

    /// <summary>True once it has waited and the ship is near enough, whatever the ship's shield does.</summary>
    private bool IsOver(Enemy enemy, PhaseState phase, Surroundings around)
    {
        return phase.Seconds >= WaitSeconds && (around.Ship.Position - enemy.Position).Length <= ShipRange;
    }

    /// <summary>With the ship range inside the hold distance the hold would never end.</summary>
    private string? ShipRangeError(string name)
    {
        if (double.IsFinite(ShipRange) && ShipRange > Distance)
        {
            return null;
        }

        return $"'{name}.shipRange' must be above 'distance'.";
    }
}

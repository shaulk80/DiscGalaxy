using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The warning before a rush: the "signal" part of a phase in game/data/enemies.json (the Rustborn raider). The enemy
/// keeps pace with the ship and turns its nose onto the point where a rush would meet it, its gun silent; the nose glows
/// brighter and brighter and a dashed line runs along it (<see cref="RaidPilot.Signal"/>). It succeeds when its time is
/// up; it never misses.
/// </summary>
/// <param name="Seconds">How long the signal lasts.</param>
/// <param name="AimLine">Pixels of the dashed line along its nose, which stays through the rush (<see cref="EnemyKind.AimLine"/>).</param>
public sealed record SignalPart(
    [property: JsonPropertyName("seconds"), JsonRequired] double Seconds,
    [property: JsonPropertyName("aimLine"), JsonRequired] double AimLine) : IPhasePart
{
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return enemy.Phase.Seconds >= Seconds ? PhaseOutcome.Success : PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return RaidPilot.Signal(enemy, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return false;
    }

    /// <summary>The share of the signal that is over.</summary>
    public double Glow(PhaseState phase)
    {
        return Math.Clamp(phase.Seconds / Seconds, 0, 1);
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.seconds", Seconds)
            ?? DataChecks.Positive($"{name}.aimLine", AimLine);
    }
}

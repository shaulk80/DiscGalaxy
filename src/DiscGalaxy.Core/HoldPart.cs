using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Waiting off the ship between attacks: the "hold" part of a phase in game/data/enemies.json (the Rustborn raider). The
/// enemy flies to the point <see cref="Distance"/> from the ship on its own side and keeps pace with the ship there,
/// nose on it, its gun silent (<see cref="RaidPilot.HoldAt"/>). It succeeds once it has waited and the ship is within
/// <see cref="ShipRange"/>; it never misses.
/// </summary>
/// <param name="Distance">Pixels from the ship it holds off at.</param>
/// <param name="WaitSeconds">The shortest the hold lasts.</param>
/// <param name="ShipRange">The hold goes on while the ship is farther than this.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its hold point keeps it from other enemies too.</param>
public sealed record HoldPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("waitSeconds"), JsonRequired] double WaitSeconds,
    [property: JsonPropertyName("shipRange"), JsonRequired] double ShipRange,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IPhasePart
{
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        var distance = (around.Ship.Position - enemy.Position).Length;
        return enemy.Phase.Seconds >= WaitSeconds && distance <= ShipRange ? PhaseOutcome.Success : PhaseOutcome.Going;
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
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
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

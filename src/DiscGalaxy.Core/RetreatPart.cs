using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Flying back out after an attack: the "retreat" part of a phase in game/data/enemies.json (the Rustborn raider). The
/// enemy flies to the point <see cref="Distance"/> from the ship on its own side, around the ship, its gun silent
/// (<see cref="RaidPilot.HoldAt"/>). It succeeds once it is back near that distance, and misses when its time is up.
/// </summary>
/// <param name="Distance">Pixels from the ship it retreats to.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
/// <param name="MaxSeconds">The longest it lasts.</param>
public sealed record RetreatPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance,
    [property: JsonPropertyName("maxSeconds"), JsonRequired] double MaxSeconds) : IPhasePart
{
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        var distance = (around.Ship.Position - enemy.Position).Length;
        if (distance >= Distance - RaidPilot.HoldRadius(Distance))
        {
            return PhaseOutcome.Success;
        }

        return enemy.Phase.Seconds >= MaxSeconds ? PhaseOutcome.Miss : PhaseOutcome.Going;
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
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance)
            ?? DataChecks.Positive($"{name}.maxSeconds", MaxSeconds);
    }
}

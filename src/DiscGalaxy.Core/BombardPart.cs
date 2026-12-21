using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Shelling the ship from afar: the "bombard" part of a phase in game/data/enemies.json (the Brakk mortar, decision
/// 0046). The enemy keeps <see cref="Distance"/> from the ship, on its own side, and backs away from a ship that comes
/// nearer (<see cref="RaidPilot.HoldAt"/>). Its mortar (<see cref="EnemyKind.Mortar"/>) winds up whenever the ship is
/// within its range, however near, wherever the nose points and whatever lies between. The part never ends by itself.
/// </summary>
/// <param name="Distance">Pixels from the ship it keeps.</param>
/// <param name="Clearance">Pixels it keeps from asteroids and the ship; its goal keeps it from other enemies too.</param>
public sealed record BombardPart(
    [property: JsonPropertyName("distance"), JsonRequired] double Distance,
    [property: JsonPropertyName("clearance"), JsonRequired] double Clearance) : IPhasePart
{
    public PhaseOutcome Outcome(Enemy enemy, Surroundings around)
    {
        return PhaseOutcome.Going;
    }

    public ShipInput Steer(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        return RaidPilot.HoldAt(enemy, Distance, Clearance, around, deltaSeconds);
    }

    public bool MayFire(Enemy enemy, ShipState ship)
    {
        return enemy.Kind.Mortar?.Reaches((ship.Position - enemy.Position).Length) ?? false;
    }

    public string? Error(string name)
    {
        return DataChecks.Positive($"{name}.distance", Distance)
            ?? DataChecks.NonNegative($"{name}.clearance", Clearance);
    }
}

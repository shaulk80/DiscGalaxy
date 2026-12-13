using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A shield on the front of an enemy's hull, the "frontShield" object of its entry in game/data/enemies.json (the
/// Brakk gunship, decision 0026): the part of the hull outline within <see cref="HalfAngle"/> of the nose, seen from
/// the enemy's center. A round, beam or missile that meets the hull there does no damage, and neither does a blast
/// whose nearest hull point lies there (<see cref="Covers"/>). The flanks and the back are open.
/// </summary>
/// <param name="HalfAngle">Radians from the nose to each end of the shielded part, less than a half turn.</param>
public sealed record FrontShieldParameters(
    [property: JsonPropertyName("halfAngle"), JsonRequired] double HalfAngle)
{
    /// <summary>True when the point lies in front of the enemy: within the shield's angle of its nose, seen from its center.</summary>
    public bool Covers(ShipState enemy, Vec2 point)
    {
        var offset = point - enemy.Position;
        return offset.Length > 0 && Math.Abs(Math.IEEERemainder(offset.Angle - enemy.Heading, Math.Tau)) <= HalfAngle;
    }

    /// <summary>The shielded part of the hull outline, in hull coordinates, from one end through the nose to the other.</summary>
    /// <param name="hull">The enemy's hull outline in hull coordinates, nose along +X (<see cref="EnemyKind.HullShape"/>).</param>
    public IReadOnlyList<Vec2> Edge(Polygon hull)
    {
        return OutlineArc.Between(hull, -HalfAngle, HalfAngle);
    }

    /// <param name="name">How error messages name this object, such as "enemies[1].frontShield".</param>
    internal string? Error(string name)
    {
        var key = $"{name}.halfAngle";
        return DataChecks.Positive(key, HalfAngle)
            ?? (HalfAngle < Math.PI ? null : $"'{key}' must be less than pi.");
    }
}

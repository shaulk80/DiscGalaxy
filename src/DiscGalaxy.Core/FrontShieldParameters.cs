using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// A shield over an enemy's nose, the "frontShield" object of its entry in game/data/enemies.json (the Brakk gunship):
/// an arc of a circle around the enemy's center, <see cref="HalfAngle"/> to each side of the nose. A round, beam or
/// missile that reaches the arc stops on it and does no damage (<see cref="Stops"/>), and a blast whose center lies
/// in front of the enemy, within the arc's angle, does no damage either (<see cref="Covers"/>). The flanks and the
/// back are open.
/// </summary>
/// <param name="Radius">Pixels from the enemy's center to the arc; more than the hull reaches at the nose.</param>
/// <param name="HalfAngle">Radians from the nose to each end of the arc.</param>
public sealed record FrontShieldParameters(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("halfAngle"), JsonRequired] double HalfAngle)
{
    /// <summary>
    /// Where the path first meets the arc of an enemy flying as given: where it enters the arc's circle, if that point
    /// is in front; 0 for a path that starts in front within the circle; null when it misses the arc.
    /// </summary>
    public double? Stops(Segment path, ShipState enemy)
    {
        if (path.EntersAt(new Circle(enemy.Position, Radius)) is not { } fraction)
        {
            return null;
        }

        return Covers(enemy, path.PointAt(fraction)) ? fraction : null;
    }

    /// <summary>True when the point lies in front of the enemy: within the arc's angle of its nose, seen from its center.</summary>
    public bool Covers(ShipState enemy, Vec2 point)
    {
        var offset = point - enemy.Position;
        return offset.Length > 0 && Math.Abs(Math.IEEERemainder(offset.Angle - enemy.Heading, Math.Tau)) <= HalfAngle;
    }

    /// <param name="name">How error messages name this object, such as "enemies[1].frontShield".</param>
    internal string? Error(string name)
    {
        return DataChecks.Positive($"{name}.radius", Radius)
            ?? DataChecks.Positive($"{name}.halfAngle", HalfAngle);
    }
}

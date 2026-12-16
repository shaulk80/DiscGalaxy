using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The values of Ram, the heavy hull's signature system (decision 0034): an armored lunge at the mouse point, whatever
/// way the nose points. It sends the ship there at <see cref="Speed"/> and keeps that speed while it runs; the first
/// target the leading side of the hull meets takes <see cref="Damage"/> and ends it. The ship takes no damage from the ram. The "ram" object of a hull's "signature"
/// in game/data/hulls.json.
/// </summary>
/// <param name="Speed">The speed the lunge starts with, toward the mouse point (<see cref="ShipMotion.Lunge"/>), px/s.</param>
/// <param name="Damage">What the ram deals to a target it meets.</param>
/// <param name="HalfAngle">
/// Radians from the direction of flight within which a target's center must lie, seen from the ship's center, for a
/// touch to count as the ram's (<see cref="Hits"/>); a target touched further round is only bumped. Less than a quarter turn.
/// </param>
public sealed record RamParameters(
    [property: JsonPropertyName("speed"), JsonRequired] double Speed,
    [property: JsonPropertyName("damage"), JsonRequired] double Damage,
    [property: JsonPropertyName("halfAngle"), JsonRequired] double HalfAngle)
{
    /// <summary>True when the point lies ahead of the moving ship: within the ram's angle of its direction of flight (of its nose at rest), seen from its center.</summary>
    public bool Hits(ShipState ship, Vec2 point)
    {
        var offset = point - ship.Position;
        return offset.Length > 0 && Math.Abs(Math.IEEERemainder(offset.Angle - Leading(ship), Math.Tau)) <= HalfAngle;
    }

    /// <summary>The direction the ram faces, in radians: the ship's direction of flight, or its nose when it is at rest.</summary>
    public static double Leading(ShipState ship)
    {
        return ship.Velocity.Length > 0 ? ship.Velocity.Angle : ship.Heading;
    }

    /// <param name="name">How error messages name this object, such as "signature.ram".</param>
    internal string? Error(string name)
    {
        var angle = $"{name}.halfAngle";
        return DataChecks.Positive($"{name}.speed", Speed)
            ?? DataChecks.Positive($"{name}.damage", Damage)
            ?? DataChecks.Positive(angle, HalfAngle)
            ?? (HalfAngle < Math.PI / 2 ? null : $"'{angle}' must be less than pi / 2.");
    }
}

using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Where an enemy's shield on the front of its hull is drawn (<see cref="FrontShieldParameters"/>, decision 0026): its
/// hull outline placed at its center and heading, shielded within <see cref="HalfAngle"/> of the nose.
/// </summary>
/// <param name="Heading">Radians the enemy points along; angles along the shield count from it.</param>
/// <param name="HalfAngle">Radians the shield covers to each side of the heading.</param>
/// <param name="Hull">The hull outline in hull coordinates, nose along +X.</param>
public readonly record struct HullShield(Vector2 Center, float Heading, float HalfAngle, Polygon Hull)
{
    /// <summary>The whole shielded part of the hull, from one end through the nose to the other.</summary>
    public Vector2[] Edge => Between(-HalfAngle, HalfAngle);

    /// <summary>The shielded hull from one angle to the other, in radians from the heading, cut to the shield's part.</summary>
    public Vector2[] Between(float from, float to)
    {
        var start = Mathf.Max(from, -HalfAngle);
        var end = Mathf.Min(to, HalfAngle);
        return [.. OutlineArc.Between(Hull, start, end).Select(Placed)];
    }

    /// <summary>Where the ray at the angle from the heading meets the hull; the center when it misses.</summary>
    public Vector2 At(float angle)
    {
        return OutlineArc.At(Hull, angle) is { } point ? Placed(point) : Center;
    }

    private Vector2 Placed(Vec2 point)
    {
        return Center + point.ToGodot().Rotated(Heading);
    }
}

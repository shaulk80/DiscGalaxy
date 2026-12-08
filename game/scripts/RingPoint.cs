using Godot;

namespace DiscGalaxy.Game;

/// <summary>One corner of the rings an asteroid is shaded on (<see cref="RockSprite"/>).</summary>
/// <param name="Position">Where it lies in the arena.</param>
/// <param name="Coordinates">Its place on the repeating rock texture.</param>
/// <param name="Shade">The color the texture is multiplied by there.</param>
public sealed record RingPoint(Vector2 Position, Vector2 Coordinates, Color Shade)
{
    /// <summary>The asteroid's middle.</summary>
    public static RingPoint Middle(Vector2 center, Vector2 offset, Color shade)
    {
        return new RingPoint(center, offset, shade);
    }

    /// <summary>The point the given share of the way from the middle to a corner of the outline.</summary>
    /// <param name="offset">Where the middle lies on the texture.</param>
    /// <param name="tile">Pixels of the arena one copy of the texture covers.</param>
    public static RingPoint On(Vector2 center, Vector2 corner, float share, Vector2 offset, float tile, Color shade)
    {
        var fromCenter = (corner - center) * share;
        return new RingPoint(center + fromCenter, offset + (fromCenter / tile), shade);
    }
}

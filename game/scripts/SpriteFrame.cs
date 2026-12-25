using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// How a hull sprite lies on its hull. The sprite covers the hull's bounding box exactly, nose along +X,
/// so a corner's place in the box is its texture coordinate. The box grows with the hull, so the same rule holds at
/// every hull size, and the bake tool (game/tools) cuts each sprite with it.
/// </summary>
public static class SpriteFrame
{
    /// <summary>Sprite pixels per arena pixel, so a sprite stays sharp on a large window.</summary>
    public const float TexelsPerPixel = 2;

    /// <summary>The bounding box of the corners.</summary>
    public static Rect2 Bounds(Vector2[] hull)
    {
        var min = new Vector2(hull.Min(corner => corner.X), hull.Min(corner => corner.Y));
        var max = new Vector2(hull.Max(corner => corner.X), hull.Max(corner => corner.Y));
        return new Rect2(min, max - min);
    }

    /// <summary>Each corner's texture coordinate, from (0, 0) at the box's top left to (1, 1) at its bottom right.</summary>
    public static Vector2[] TextureCoordinates(Vector2[] hull)
    {
        var bounds = Bounds(hull);
        return [.. hull.Select(corner => (corner - bounds.Position) / bounds.Size)];
    }
}

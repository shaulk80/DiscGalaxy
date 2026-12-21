using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>Finds the dark mouth painted in the middle of a mortar's sprite, so a check can compare it with the muzzle in the data.</summary>
public static class SpriteMouth
{
    /// <summary>A pixel whose red, green and blue add up to less than this belongs to the mouth; the steel ring around it is brighter.</summary>
    private const float DarkBelow = 0.43f;

    private static readonly Vector2I[] Neighbors = [Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right];

    /// <summary>The middle of the mouth in the hull's frame (nose along +X); null when the sprite is missing or its middle is not dark.</summary>
    /// <param name="hull">The hull outline the sprite was cut to.</param>
    public static Vector2? Center(string spriteId, Polygon hull)
    {
        var image = ArtSprites.Sprite(spriteId)?.GetImage();
        if (image is null)
        {
            return null;
        }

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        var mouth = DarkAround(image, image.GetSize() / 2);
        if (mouth.Count == 0)
        {
            return null;
        }

        var first = new Vector2(mouth.Min(pixel => pixel.X), mouth.Min(pixel => pixel.Y));
        var last = new Vector2(mouth.Max(pixel => pixel.X) + 1, mouth.Max(pixel => pixel.Y) + 1);
        var bounds = SpriteFrame.Bounds([.. hull.Corners.Select(corner => corner.ToGodot())]);
        return bounds.Position + ((first + last) / 2 / image.GetSize() * bounds.Size);
    }

    /// <summary>The dark pixels joined to the start; empty when the start is not dark.</summary>
    private static HashSet<Vector2I> DarkAround(Image image, Vector2I start)
    {
        var area = new Rect2I(Vector2I.Zero, image.GetSize());
        var found = new HashSet<Vector2I>();
        var open = new Stack<Vector2I>([start]);
        while (open.TryPop(out var pixel))
        {
            if (!area.HasPoint(pixel) || !IsDark(image.GetPixelv(pixel)) || !found.Add(pixel))
            {
                continue;
            }

            foreach (var step in Neighbors)
            {
                open.Push(pixel + step);
            }
        }

        return found;
    }

    private static bool IsDark(Color color)
    {
        return color.R + color.G + color.B < DarkBelow;
    }
}

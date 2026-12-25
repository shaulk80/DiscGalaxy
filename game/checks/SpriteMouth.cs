using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game.Checks;

/// <summary>Finds the dark mouth or hatch painted in the middle of the sprite of a mortar or a mine layer, so a check can compare it with the muzzle in the data.</summary>
public static class SpriteMouth
{
    /// <summary>A pixel darker than this share of the hull's median brightness belongs to the mouth; the ring around it is brighter, on a dark hull as on a pale one.</summary>
    private const float DarkShare = 0.6f;

    private static readonly Vector2I[] Neighbors = [Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right];

    /// <summary>The middle of the mouth in the hull's frame (nose along +X); null when its middle is not dark.</summary>
    /// <param name="hull">The hull outline the sprite was cut to.</param>
    public static Vector2? Center(Image image, Polygon hull)
    {
        var mouth = DarkAround(image, image.GetSize() / 2, MedianBrightness(image) * DarkShare);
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
    private static HashSet<Vector2I> DarkAround(Image image, Vector2I start, float darkBelow)
    {
        var area = new Rect2I(Vector2I.Zero, image.GetSize());
        var found = new HashSet<Vector2I>();
        var open = new Stack<Vector2I>([start]);
        while (open.TryPop(out var pixel))
        {
            if (!area.HasPoint(pixel) || Brightness(image.GetPixelv(pixel)) >= darkBelow || !found.Add(pixel))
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

    /// <summary>The median over the painted pixels, those that are not clear.</summary>
    private static float MedianBrightness(Image image)
    {
        var painted = new List<float>();
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < image.GetWidth(); x++)
            {
                var color = image.GetPixel(x, y);
                if (color.A > 0.5f)
                {
                    painted.Add(Brightness(color));
                }
            }
        }

        painted.Sort();
        return painted.Count == 0 ? 0 : painted[painted.Count / 2];
    }

    private static float Brightness(Color color)
    {
        return color.R + color.G + color.B;
    }
}

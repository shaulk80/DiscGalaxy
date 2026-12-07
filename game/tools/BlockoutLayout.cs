using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Spike of M5: where a hull lies in its blockout and in the render made from it: its bounding box, scaled to fill a
/// share of the square image and centered. The cut takes the sprite from the same frame of the render.
/// </summary>
public static class BlockoutLayout
{
    /// <summary>Pixels of the square blockout: about one megapixel, what the image models work at.</summary>
    public const int ImageSize = 1024;

    /// <summary>The hull's longer side, as a share of the image; the rest is margin for the model.</summary>
    private const float FrameShare = 0.75f;

    /// <summary>The hull's bounding box in a square image of the given size.</summary>
    public static Rect2I Frame(Rect2 bounds, int imageSize)
    {
        var scale = FrameShare * imageSize / Mathf.Max(bounds.Size.X, bounds.Size.Y);
        var size = new Vector2I(Mathf.RoundToInt(bounds.Size.X * scale), Mathf.RoundToInt(bounds.Size.Y * scale));
        return new Rect2I((new Vector2I(imageSize, imageSize) - size) / 2, size);
    }
}

using Godot;

namespace DiscGalaxy.Game.Tools;

/// <summary>
/// Spike of M5: makes a square image tile without seams. The image is blended with a copy of itself moved by half its
/// size: the copy alone at the edges, where its own seam is out of sight in the middle, and the original alone in the
/// middle. Rock and nebula hide the soft double image in between.
/// </summary>
public static class SeamlessTexture
{
    public static Image From(Image source)
    {
        var size = source.GetWidth();
        var half = size / 2;
        var result = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var weight = Middle(x, size) * Middle(y, size);
                var moved = source.GetPixel((x + half) % size, (y + half) % size);
                result.SetPixel(x, y, moved.Lerp(source.GetPixel(x, y), weight));
            }
        }

        return result;
    }

    /// <summary>0 at both edges, 1 in the middle, easing in between.</summary>
    private static float Middle(int position, int size)
    {
        var fromEdge = 1 - Mathf.Abs((2f * position / (size - 1)) - 1);
        return Mathf.SmoothStep(0, 1, fromEdge);
    }
}

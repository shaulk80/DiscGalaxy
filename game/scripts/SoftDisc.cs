using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a disc with a soft edge: smaller, stronger discs stacked on a wide faint one, so fire and smoke fade out
/// at their rims instead of ending in a hard circle.
/// </summary>
public static class SoftDisc
{
    /// <summary>Each layer's radius as a share of the whole, from the rim in.</summary>
    private static readonly float[] Radii = [1f, 0.78f, 0.55f];

    /// <summary>Each layer's share of the color's alpha; stacked, the middle reaches about the full color.</summary>
    private static readonly float[] Strengths = [0.3f, 0.45f, 0.7f];

    public static void Draw(CanvasItem canvas, Vector2 center, float radius, Color color)
    {
        var batch = new TriangleBatch();
        Add(batch, center, radius, color);
        batch.Draw(canvas);
    }

    /// <summary>The disc of <see cref="Draw"/>, added to a batch drawn later with other shapes.</summary>
    public static void Add(TriangleBatch batch, Vector2 center, float radius, Color color)
    {
        if (radius <= 0 || color.A <= 0)
        {
            return;
        }

        for (var layer = 0; layer < Radii.Length; layer++)
        {
            batch.AddDisc(center, radius * Radii[layer], color with { A = color.A * Strengths[layer] });
        }
    }
}

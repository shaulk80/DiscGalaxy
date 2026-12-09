using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Drawing helpers for the code-drawn effects: a tapered stroke whose width and color run from one end to the
/// other (a tracer's streak, a beam's fading end, a flash's tongue), and a flicker that changes every frame
/// but is the same for the same frame and salt, so a burning effect reads as alive without random state.
/// </summary>
public static class GlowStroke
{
    private const float MinHalfWidth = 0.05f;

    /// <summary>
    /// A quad from <paramref name="from"/> to <paramref name="to"/>, as wide as twice the half widths at each end,
    /// its color blended from one end to the other; a half width of 0 ends in a point.
    /// </summary>
    public static void Draw(CanvasItem canvas, Vector2 from, Vector2 to, float fromHalf, float toHalf, Color fromColor, Color toColor)
    {
        var along = to - from;
        if (along.LengthSquared() <= 0)
        {
            return;
        }

        // Two corners in one place would fail the polygon's triangulation, so a point stays a hair wide.
        fromHalf = Mathf.Max(fromHalf, MinHalfWidth);
        toHalf = Mathf.Max(toHalf, MinHalfWidth);
        var side = along.Normalized().Orthogonal();
        Vector2[] corners = [from + (side * fromHalf), to + (side * toHalf), to - (side * toHalf), from - (side * fromHalf)];
        Color[] colors = [fromColor, toColor, toColor, fromColor];
        canvas.DrawPolygon(corners, colors);
    }

    /// <summary>A number from 0 to 1 for this frame and salt; another salt gives an unrelated one.</summary>
    public static float Flicker(ulong salt)
    {
        var mixed = SplitMix.Mix((Engine.GetProcessFrames() * 0x9E3779B97F4A7C15UL) ^ salt);
        return (mixed >> 40) / (float)(1UL << 24);
    }
}

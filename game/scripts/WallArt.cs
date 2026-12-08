using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena wall as an energy barrier: a bright edge on the wall's circle with a glow that fades inward over
/// the arena and a short haze outside, emitters along it, and slow ripples running along the ring. Space outside the
/// wall is shaded darker, so it reads as out of bounds. It brightens where
/// the ship comes near, so the wall announces itself before the bump. Only the part in view is drawn; the edge's
/// colors are above 1, so it blooms with the 2D glow.
/// </summary>
public static class WallArt
{
    /// <summary>Pixels of the wall each segment covers.</summary>
    private const float SegmentLength = 8;

    /// <summary>Pixels the glow reaches inward, and the haze outward.</summary>
    private const float GlowDepth = 90;

    private const float HazeDepth = 16;

    /// <summary>How dark space outside the wall is shaded.</summary>
    private const float OutsideAlpha = 0.6f;

    private const float EdgeWidth = 3;

    /// <summary>Pixels along the wall between two emitters, and an emitter's radius.</summary>
    private const float EmitterSpacing = 220;

    private const float EmitterRadius = 3.5f;

    /// <summary>Pixels along the wall from one ripple crest to the next, of the long and the short ripple.</summary>
    private const float LongRipple = 700;

    private const float ShortRipple = 230;

    /// <summary>Pixels per second the ripples run along the wall.</summary>
    private const float RippleSpeed = 90;

    /// <summary>Within these pixels of the ship the wall brightens, the more the nearer.</summary>
    private const float NearReach = 450;

    /// <summary>How bright the wall is far from the ship, how much the ripples add, and how much the ship's nearness adds.</summary>
    private const float BaseGlow = 0.7f;

    private const float RippleGlow = 0.35f;

    private const float NearGlow = 0.9f;

    private const float GlowAlpha = 0.22f;

    private const float HazeAlpha = 0.18f;

    private static readonly Color EdgeColor = new(1.5f, 0.42f, 0.68f);

    private static readonly Color GlowColor = new(1f, 0.25f, 0.5f);

    private static readonly Color EmitterColor = new(2.2f, 1.1f, 1.5f);

    public static void Draw(CanvasItem canvas, WallView view)
    {
        if (VisibleHalfAngle(view) is not { } halfAngle)
        {
            return;
        }

        var radius = view.Radius;
        var middle = view.ViewCenter.LengthSquared() > 0 ? view.ViewCenter.Angle() : 0;
        var step = SegmentLength / radius;
        var count = Mathf.CeilToInt(2 * halfAngle / step);
        var seconds = Time.GetTicksMsec() / 1000f;
        var edge = new Vector2[count + 1];
        var edgeColors = new Color[count + 1];
        var glows = new float[count + 1];
        for (var index = 0; index <= count; index++)
        {
            var angle = middle - halfAngle + (index * step);
            edge[index] = Vector2.Right.Rotated(angle) * radius;
            glows[index] = Glow(edge[index], angle, radius, seconds, view.Ship);
            edgeColors[index] = (EdgeColor * glows[index]) with { A = 1 };
        }

        DrawOutside(canvas, edge, view.HalfSize * 2);
        for (var index = 0; index < count; index++)
        {
            DrawBand(canvas, edge[index], edge[index + 1], glows[index], glows[index + 1], -GlowDepth, GlowAlpha);
            DrawBand(canvas, edge[index], edge[index + 1], glows[index], glows[index + 1], HazeDepth, HazeAlpha);
        }

        canvas.DrawPolylineColors(edge, edgeColors, EdgeWidth, true);
        DrawEmitters(canvas, view, middle, halfAngle, seconds);
    }

    /// <summary>
    /// Half the angle of the wall that lies within reach of the view, around the view's direction from the arena's
    /// center; the full turn when the view holds the whole wall, null when it holds none of it.
    /// </summary>
    private static float? VisibleHalfAngle(WallView view)
    {
        var reach = view.HalfSize + GlowDepth;
        var distance = view.ViewCenter.Length();
        if (Mathf.Abs(distance - view.Radius) > reach)
        {
            return null;
        }

        if (distance < 1 || reach >= distance + view.Radius)
        {
            return Mathf.Pi;
        }

        var cosine = ((distance * distance) + (view.Radius * view.Radius) - (reach * reach)) / (2 * distance * view.Radius);
        return Mathf.Acos(Mathf.Clamp(cosine, -1, 1));
    }

    /// <summary>How bright the wall is at a point: its ripples, and how near the ship is.</summary>
    /// <param name="angle">The point's angle around the arena's center.</param>
    private static float Glow(Vector2 point, float angle, float radius, float seconds, Vector2 ship)
    {
        var run = seconds * RippleSpeed;
        var ripple = (0.6f * Ripple(angle, radius, LongRipple, run)) + (0.4f * Ripple(angle, radius, ShortRipple, -0.7f * run));
        var near = Mathf.Clamp(1 - (point.DistanceTo(ship) / NearReach), 0, 1);
        return BaseGlow + (RippleGlow * (0.5f + (0.5f * ripple))) + (NearGlow * near * near);
    }

    /// <summary>
    /// A ripple of about the given length running along the wall, from -1 to 1: a whole number of them fits around the
    /// wall, so the ripples meet up where the angle wraps.
    /// </summary>
    /// <param name="run">Pixels the ripple has run along the wall.</param>
    private static float Ripple(float angle, float radius, float length, float run)
    {
        var crests = Crests(radius, length);
        return Mathf.Sin(crests * (angle - (run / radius)));
    }

    /// <summary>How many of a length along the wall fit around it, at least one.</summary>
    private static int Crests(float radius, float length)
    {
        return Mathf.Max(1, Mathf.RoundToInt(Mathf.Tau * radius / length));
    }

    /// <summary>One segment of glow from the wall's edge, fading out <paramref name="depth"/> pixels away (inward when negative).</summary>
    private static void DrawBand(CanvasItem canvas, Vector2 from, Vector2 to, float fromGlow, float toGlow, float depth, float alpha)
    {
        var fromFar = from + (from.Normalized() * depth);
        var toFar = to + (to.Normalized() * depth);
        var fromColor = GlowColor with { A = alpha * fromGlow };
        var toColor = GlowColor with { A = alpha * toGlow };
        var clear = GlowColor with { A = 0 };
        canvas.DrawPrimitive([from, to, toFar, fromFar], [fromColor, toColor, clear, clear], []);
    }

    /// <summary>The dark shade over space outside the wall, from its edge out past the view.</summary>
    private static void DrawOutside(CanvasItem canvas, Vector2[] edge, float depth)
    {
        var dark = Colors.Black with { A = OutsideAlpha };
        Color[] shade = [dark, dark, dark, dark];
        for (var index = 0; index + 1 < edge.Length; index++)
        {
            var from = edge[index];
            var to = edge[index + 1];
            canvas.DrawPrimitive([from, to, to + (to.Normalized() * depth), from + (from.Normalized() * depth)], shade, []);
        }
    }

    /// <summary>The emitters in view: bright points at even places along the wall, pulsing out of step.</summary>
    private static void DrawEmitters(CanvasItem canvas, WallView view, float middle, float halfAngle, float seconds)
    {
        var emitters = Crests(view.Radius, EmitterSpacing);
        var spacing = Mathf.Tau / emitters;
        var first = Mathf.CeilToInt((middle - halfAngle) / spacing);
        var last = Mathf.FloorToInt((middle + halfAngle) / spacing);
        for (var index = first; index <= last; index++)
        {
            var point = Vector2.Right.Rotated(index * spacing) * view.Radius;
            var pulse = 0.75f + (0.25f * Mathf.Sin((seconds * 2.5f) + (Mathf.PosMod(index, emitters) * 1.3f)));
            canvas.DrawCircle(point, EmitterRadius * 2.5f, GlowColor with { A = 0.25f * pulse });
            canvas.DrawCircle(point, EmitterRadius, (EmitterColor * pulse) with { A = 1 });
        }
    }
}

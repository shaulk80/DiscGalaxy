using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a band of a ring (<see cref="RingArc"/>) whose color runs from its inner edge to its outer one: a shockwave's
/// front, a smoke ring, a ripple along a shield; it may wobble in and out (<see cref="RingArc.Wobble"/>). Drawn as
/// short quads in one draw call (<see cref="TriangleBatch"/>), since a ring is no simple polygon.
/// </summary>
public static class RingBand
{
    /// <summary>Radians each quad covers at most: a full ring is 48 of them.</summary>
    private const float MaxStep = Mathf.Tau / 48;

    public static void Draw(CanvasItem canvas, RingArc arc, Color innerColor, Color outerColor)
    {
        var batch = new TriangleBatch();
        Add(batch, arc, innerColor, outerColor);
        batch.Draw(canvas);
    }

    /// <summary>The band of <see cref="Draw"/>, added to a batch drawn later with other shapes.</summary>
    public static void Add(TriangleBatch batch, RingArc arc, Color innerColor, Color outerColor)
    {
        var span = arc.To - arc.From;
        if (span <= 0 || arc.Outer <= arc.Inner)
        {
            return;
        }

        var steps = Mathf.Max(1, Mathf.CeilToInt(span / MaxStep));
        var previous = Spoke(arc, arc.From);
        for (var step = 1; step <= steps; step++)
        {
            var next = Spoke(arc, arc.From + (span * step / steps));
            batch.AddQuad(
                arc.Center + (previous * arc.Inner),
                arc.Center + (previous * arc.Outer),
                arc.Center + (next * arc.Outer),
                arc.Center + (next * arc.Inner),
                innerColor,
                outerColor,
                outerColor,
                innerColor);
            previous = next;
        }
    }

    /// <summary>The unit vector at the angle, stretched by the band's wobble there.</summary>
    private static Vector2 Spoke(RingArc arc, float angle)
    {
        return Vector2.Right.Rotated(angle) * arc.Scale(angle);
    }
}

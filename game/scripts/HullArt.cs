using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: draws a hull in the rich line art from its outline alone, so any hull in the data gets the look:
/// a filled body, an inner plate with bevel lines to the corners, a cockpit toward the nose, engine glow on the edges
/// that face back, and a bright outline. Seen from above and lit evenly, so a turning ship carries no fixed light.
/// </summary>
public static class HullArt
{
    /// <summary>How far the inner plate's corners lie from the center, as a share of the outline's.</summary>
    private const float PlateShare = 0.6f;

    /// <summary>An edge faces back when its outward normal points at least this much against the nose.</summary>
    private const float BackFacing = 0.7f;

    /// <summary>An engine's glow, as a share of its edge's length.</summary>
    private const float EngineShare = 0.14f;

    private const float MinEngine = 1.5f;

    /// <summary>The cockpit sits this share of the reach ahead of the center.</summary>
    private const float CanopyAhead = 0.3f;

    private const float CanopyShare = 0.09f;

    private static readonly Color FlashFill = new(1f, 0.35f, 0.35f, 0.85f);

    /// <param name="outline">The hull's corners, in the canvas's coordinates.</param>
    /// <param name="forward">Unit vector along the nose, in the canvas's coordinates.</param>
    public static void Draw(CanvasItem canvas, Vector2[] outline, Vector2 forward, HullColors colors, bool flashing)
    {
        var center = Center(outline);
        var plate = outline.Select(corner => center + ((corner - center) * PlateShare)).ToArray();
        canvas.DrawColoredPolygon(outline, flashing ? FlashFill : colors.Fill);
        canvas.DrawColoredPolygon(plate, colors.Plate);
        for (var index = 0; index < outline.Length; index++)
        {
            canvas.DrawLine(outline[index], plate[index], colors.Panel, 1, true);
        }

        canvas.DrawPolyline([.. plate, plate[0]], colors.Panel, 1, true);
        DrawEngines(canvas, outline, forward, colors.Engine);
        var reach = outline.Max(corner => (corner - center).Length());
        canvas.DrawCircle(center + (forward * reach * CanopyAhead), reach * CanopyShare, colors.Canopy);
        canvas.DrawPolyline([.. outline, outline[0]], flashing ? Colors.White : colors.Line, 1.5f, true);
    }

    /// <summary>The average of the corners: near enough to the middle of a hull to place the plate and the cockpit.</summary>
    public static Vector2 Center(Vector2[] outline)
    {
        return outline.Aggregate(Vector2.Zero, (sum, corner) => sum + corner) / outline.Length;
    }

    /// <summary>A glow on the middle of each edge that faces back, sized by the edge, with a faint halo.</summary>
    private static void DrawEngines(CanvasItem canvas, Vector2[] outline, Vector2 forward, Color color)
    {
        var turn = SignedArea(outline) > 0 ? 1 : -1;
        for (var index = 0; index < outline.Length; index++)
        {
            var from = outline[index];
            var to = outline[(index + 1) % outline.Length];
            var edge = to - from;
            var outward = new Vector2(edge.Y, -edge.X).Normalized() * turn;
            if (outward.Dot(forward) > -BackFacing)
            {
                continue;
            }

            var middle = (from + to) / 2;
            var size = Mathf.Max(MinEngine, edge.Length() * EngineShare);
            canvas.DrawCircle(middle, size * 1.8f, color with { A = 0.12f });
            canvas.DrawCircle(middle, size, color);
        }
    }

    /// <summary>Positive when the corners run one way round, negative the other; tells which side of an edge is outside.</summary>
    private static float SignedArea(Vector2[] outline)
    {
        var sum = 0f;
        for (var index = 0; index < outline.Length; index++)
        {
            sum += outline[index].Cross(outline[(index + 1) % outline.Length]);
        }

        return sum / 2;
    }
}

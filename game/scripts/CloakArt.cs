using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the shimmer of a cloaked enemy (decision 0059): its hull's outline, faint, with brighter waves that run round it,
/// and a flash of the whole outline as the cloak comes on or goes off. Strengths, the color and the waves are in
/// game/data/art/cloak.json (<see cref="Core.CloakLook"/>).
/// </summary>
public static class CloakArt
{
    /// <summary>Pixels between two points of the outline, short enough for a wave to fade evenly along a long edge.</summary>
    private const float PointGap = 6;

    /// <summary>How narrow a wave is: the outline between two waves stays dark for longer than it is bright.</summary>
    private const float WaveSharpness = 3;

    /// <param name="outline">The hull's corners, in the canvas's coordinates.</param>
    /// <param name="flash">From 1, just cloaked, to 0, settled.</param>
    /// <param name="seconds">The arena's clock, for the waves; it stops in the tactical pause.</param>
    public static void DrawShimmer(CanvasItem canvas, Vector2[] outline, float flash, float seconds)
    {
        var look = ArtStore.Current.Cloak;
        var color = look.Color.ToGodot();
        canvas.DrawColoredPolygon(outline, color with { A = (float)look.Fill });

        var points = Subdivided(outline);
        var turned = seconds * (float)look.WaveTurnsPerSecond;
        var steady = (float)look.RimStrength + ((float)look.FlashStrength * flash);
        var colors = points.Select((_, index) => color with { A = Mathf.Min(1, steady + ((float)look.WaveStrength * Wave(((float)index / points.Length) - turned, look.Waves))) }).ToArray();
        canvas.DrawPolylineColors(points, colors, (float)look.RimWidth, true);
    }

    /// <summary>The outline's flash over a hull that has just come out of its cloak.</summary>
    /// <param name="flash">From 1, just uncloaked, to 0, over.</param>
    public static void DrawFlash(CanvasItem canvas, Vector2[] outline, float flash)
    {
        var look = ArtStore.Current.Cloak;
        canvas.DrawPolyline([.. outline, outline[0]], look.Color.ToGodot() with { A = (float)look.FlashStrength * flash }, (float)look.RimWidth * 2, true);
    }

    /// <summary>How high the waves stand at a share of the way round the outline, 0 to 1.</summary>
    private static float Wave(float share, int waves)
    {
        var height = 0.5f + (0.5f * Mathf.Cos(Mathf.Tau * share * waves));
        return Mathf.Pow(height, WaveSharpness);
    }

    /// <summary>The closed outline with points along its edges, so its brightness can change along them.</summary>
    private static Vector2[] Subdivided(Vector2[] outline)
    {
        var points = new List<Vector2>();
        for (var index = 0; index < outline.Length; index++)
        {
            var from = outline[index];
            var to = outline[(index + 1) % outline.Length];
            var steps = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / PointGap));
            points.AddRange(Enumerable.Range(0, steps).Select(step => from.Lerp(to, (float)step / steps)));
        }

        return [.. points, outline[0]];
    }
}

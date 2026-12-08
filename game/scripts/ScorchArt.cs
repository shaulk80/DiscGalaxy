using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the burn marks of a damaged hull (<see cref="ScorchLayout"/>) in the hull's frame: a ragged soot blotch with
/// a dark core for each mark the hull left has passed, and below 30% a glowing ember flickering in each.
/// </summary>
public static class ScorchArt
{
    /// <summary>Embers glow in the marks below this share of the hull left.</summary>
    private const float EmberBelow = 0.3f;

    private const int BlotchCorners = 9;

    /// <summary>Frames an ember holds one brightness.</summary>
    private const ulong EmberFrames = 5;

    private static readonly Color Soot = new(0.05f, 0.035f, 0.03f);

    private static readonly Color Ember = new(2.2f, 0.9f, 0.25f);

    public static void Draw(CanvasItem canvas, IReadOnlyList<ScorchMark> marks, float condition)
    {
        for (var index = 0; index < marks.Count; index++)
        {
            var mark = marks[index];
            if (condition >= mark.ShowsBelow)
            {
                continue;
            }

            var center = mark.Center.ToGodot();
            var radius = (float)mark.Radius;
            canvas.DrawColoredPolygon(Blotch(center, radius, index), Soot with { A = 0.6f });
            canvas.DrawCircle(center, radius * 0.45f, Soot with { A = 0.85f });
            if (condition < EmberBelow)
            {
                canvas.DrawCircle(center, radius * 0.22f, Ember with { A = Flicker(index) });
            }
        }
    }

    /// <summary>A ragged ring of corners, at most the mark's radius from its center; each mark gets its own shape.</summary>
    private static Vector2[] Blotch(Vector2 center, float radius, int index)
    {
        var corners = new Vector2[BlotchCorners];
        for (var corner = 0; corner < BlotchCorners; corner++)
        {
            var reach = 0.65f + (0.35f * (0.5f + (0.5f * Mathf.Sin((corner * 2.3f) + (index * 1.9f)))));
            corners[corner] = center + (Vector2.Right.Rotated(Mathf.Tau * corner / BlotchCorners) * radius * reach);
        }

        return corners;
    }

    /// <summary>An ember's alpha, from 0.5 to 1, changing every few frames and out of step with the other embers.</summary>
    private static float Flicker(int index)
    {
        var step = (Engine.GetProcessFrames() / EmberFrames) + (ulong)(index * 7);
        return 0.5f + (0.5f * (SplitMix.Mix(step) % 100 / 100f));
    }
}

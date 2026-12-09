using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the tactical pause's mark of a target in view, or of the player's ship, in screen pixels: corner brackets
/// around it, a hull bar below, and its name and hull above it. The color tells the hull left: green, yellow below
/// 60%, red below 30%.
/// </summary>
public sealed class TargetMarks(CanvasItem canvas, LabelBoard labels)
{
    private const float BracketGap = 6;

    private const float BracketLength = 7;

    private const float HullBarHeight = 4;

    private static readonly Color Whole = new(0.45f, 1f, 0.75f);

    private static readonly Color Worn = new(1f, 0.85f, 0.3f);

    private static readonly Color Failing = new(1f, 0.3f, 0.25f);

    private static readonly Color BarBack = new(0, 0, 0, 0.6f);

    public static Color ConditionColor(double condition)
    {
        if (condition < 0.3)
        {
            return Failing;
        }

        return condition < 0.6 ? Worn : Whole;
    }

    /// <summary>Keeps every label out of the mark's brackets and hull bar; call it for all marks before drawing any.</summary>
    /// <param name="center">The target's center in screen pixels.</param>
    /// <param name="radius">Its radius in screen pixels.</param>
    public void Reserve(Vector2 center, float radius)
    {
        var half = radius + BracketGap;
        labels.Reserve(new Rect2(center.X - half, center.Y - half, 2 * half, (2 * half) + 4 + HullBarHeight));
    }

    /// <param name="center">The target's center in screen pixels.</param>
    /// <param name="radius">Its radius in screen pixels.</param>
    public void Draw(Vector2 center, float radius, ITarget target)
    {
        Draw(center, radius, target.Condition, PauseTexts.TargetName(target));
    }

    /// <param name="center">The center in screen pixels.</param>
    /// <param name="radius">The radius in screen pixels.</param>
    /// <param name="condition">The hull left, 0 to 1.</param>
    /// <param name="label">The name and hull shown above the mark.</param>
    public void Draw(Vector2 center, float radius, double condition, string label)
    {
        var color = ConditionColor(condition);
        var half = radius + BracketGap;
        DrawBrackets(center, half, color);

        var bar = new Rect2(center.X - half, center.Y + half + 4, 2 * half, HullBarHeight);
        canvas.DrawRect(bar, BarBack);
        canvas.DrawRect(bar with { Size = new Vector2(bar.Size.X * (float)condition, bar.Size.Y) }, color);
        labels.DrawAbove(label, new Vector2(center.X, center.Y - half - 2), color);
    }

    private void DrawBrackets(Vector2 center, float half, Color color)
    {
        Vector2[] corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];
        foreach (var corner in corners)
        {
            var point = center + (corner * half);
            canvas.DrawLine(point, point - new Vector2(corner.X * BracketLength, 0), color, 2);
            canvas.DrawLine(point, point - new Vector2(0, corner.Y * BracketLength), color, 2);
        }
    }
}

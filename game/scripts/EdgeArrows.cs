using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The tactical pause's arrows to targets outside the field of view: each sits at the field's edge on the line from
/// the field's middle toward its target. Targets whose arrows would land close together share one arrow, with a
/// line each (kind, hull, distance), stacked on the side of the arrow that faces the middle.
/// </summary>
/// <param name="hud">A part of the field that arrows keep out of: one that would land in it moves up to its top.</param>
public sealed class EdgeArrows(CanvasItem canvas, Rect2 field, Rect2 hud, LabelBoard labels)
{
    private const float EdgeMargin = 20;

    private const float ArrowSize = Dart.Size;

    /// <summary>Screen pixels between the tips of two arrows that are drawn as one.</summary>
    private const float ShareDistance = 40;

    private const float TextGap = 6;

    private readonly List<Group> _groups = [];

    /// <param name="target">The target's center in screen pixels, outside the field.</param>
    /// <param name="distance">World pixels from the ship to the target.</param>
    /// <param name="mark">The target the arrow points to.</param>
    public void Add(Vector2 target, ITarget mark, double distance)
    {
        var middle = field.GetCenter();
        var toTarget = target - middle;
        var room = (field.Size / 2) - new Vector2(EdgeMargin, EdgeMargin);
        var tip = Dart.EdgeTip(middle, room, toTarget);
        if (hud.HasPoint(tip))
        {
            tip.Y = hud.Position.Y - EdgeMargin;
        }

        var line = new Line(PauseTexts.TargetFar(mark, distance), TargetMarks.ConditionColor(mark.Condition));
        var group = _groups.Find(other => other.Tip.DistanceTo(tip) < ShareDistance);
        if (group is null)
        {
            _groups.Add(new Group(tip, toTarget.Normalized(), [line]));
        }
        else
        {
            group.Lines.Add(line);
        }
    }

    /// <summary>Keeps every label out of the arrows; call it after the last <see cref="Add"/> and before any label is drawn.</summary>
    public void Reserve()
    {
        foreach (var group in _groups)
        {
            labels.Reserve(new Rect2(group.Tip - new Vector2(ArrowSize, ArrowSize), new Vector2(2 * ArrowSize, 2 * ArrowSize)));
        }
    }

    public void Draw()
    {
        foreach (var group in _groups)
        {
            DrawGroup(group);
        }
    }

    private void DrawGroup(Group group)
    {
        var along = group.Along;
        var back = group.Tip - (along * ArrowSize);
        Dart.Draw(canvas, group.Tip, along, group.Lines[0].Color);

        // Lines stack away from the arrow's end of the field: up from the bottom, down from the top.
        var stack = back.Y > field.GetCenter().Y ? -1 : 1;
        var lineHeight = labels.LineHeight;
        for (var index = 0; index < group.Lines.Count; index++)
        {
            var line = group.Lines[index];
            var size = labels.Measure(line.Text);
            var corner = TextCorner(back, along, size) + new Vector2(0, stack * index * lineHeight);
            labels.Draw(line.Text, new Rect2(corner, size), line.Color, stack);
        }
    }

    /// <summary>The top left of the first line: beside the arrow toward the middle, or above or below it for an arrow pointing up or down.</summary>
    private static Vector2 TextCorner(Vector2 back, Vector2 along, Vector2 size)
    {
        if (along.X > 0.5f)
        {
            return new Vector2(back.X - TextGap - size.X, back.Y - (size.Y / 2));
        }

        if (along.X < -0.5f)
        {
            return new Vector2(back.X + TextGap, back.Y - (size.Y / 2));
        }

        var y = along.Y > 0 ? back.Y - TextGap - size.Y : back.Y + TextGap;
        return new Vector2(back.X - (size.X / 2), y);
    }

    private sealed record Line(string Text, Color Color);

    private sealed record Group(Vector2 Tip, Vector2 Along, List<Line> Lines);
}

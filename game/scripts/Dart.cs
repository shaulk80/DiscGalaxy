using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// A long dart with a notched tail and a dark rim, so its direction reads at a glance (owner: plain triangles did not
/// show where they pointed); the arrows to things out of view (<see cref="EdgeArrows"/>, <see cref="PortalPointer"/>, <see cref="MissilePointers"/>, <see cref="TeleportPointers"/>).
/// </summary>
public static class Dart
{
    /// <summary>Length of a dart from tip to tail, in screen pixels.</summary>
    public const float Size = 22;

    /// <summary>Half the dart's width at its tail, as a share of its length.</summary>
    private const float HalfWidth = 0.4f;

    /// <summary>How far the notch in the tail reaches toward the tip, as a share of the length.</summary>
    private const float Notch = 0.6f;

    private static readonly Color Rim = new(0, 0, 0, 0.8f);

    /// <summary>Where on the edge of a box around the middle a dart toward a target outside it puts its tip.</summary>
    /// <param name="room">Half the box's width and height.</param>
    /// <param name="toTarget">From the middle to the target.</param>
    public static Vector2 EdgeTip(Vector2 middle, Vector2 room, Vector2 toTarget)
    {
        return middle + (toTarget * Mathf.Min(Room(room.X, toTarget.X), Room(room.Y, toTarget.Y)));
    }

    /// <param name="along">Unit vector from the tail to the tip.</param>
    /// <param name="size">Its length in screen pixels.</param>
    public static void Draw(CanvasItem canvas, Vector2 tip, Vector2 along, Color color, float size = Size)
    {
        var side = along.Orthogonal() * (size * HalfWidth);
        var back = tip - (along * size);
        var notch = tip - (along * (size * Notch));
        Vector2[] dart = [tip, back + side, notch, back - side];
        canvas.DrawColoredPolygon(dart, color);
        canvas.DrawPolyline([.. dart, tip], Rim, 1.5f, true);
    }

    /// <summary>How much of the way to the target fits on one axis; unlimited when the target is straight along the other.</summary>
    private static float Room(float room, float toTarget)
    {
        return Mathf.Abs(toTarget) < 1e-3f ? float.MaxValue : room / Mathf.Abs(toTarget);
    }
}

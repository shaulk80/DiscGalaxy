using Godot;

namespace DiscGalaxy.Game;

/// <summary>Vector-display look: thin glowing lines on near black, dust as short streaks.</summary>
public sealed class LineArtPainter : StylePainter
{
    private static readonly Color GridColor = new(0.12f, 0.22f, 0.32f);

    private static readonly Color AxisColor = new(0.3f, 0.5f, 0.7f);

    private static readonly Color ShipColor = new(0.45f, 1f, 0.75f);

    private static readonly Color NearSpeckColor = new(0.85f, 0.9f, 1f);

    private static readonly Color FarSpeckColor = new(0.45f, 0.5f, 0.65f);

    private static readonly Color WallColor = new(1f, 0.35f, 0.5f);

    private static readonly Color AsteroidColor = new(0.75f, 0.7f, 0.6f);

    private static readonly Color ArrowColor = new(1f, 0.85f, 0.3f, 0.8f);

    public override Color Background => new(0.02f, 0.03f, 0.06f);

    public override void DrawGridLine(CanvasItem canvas, Vector2 from, Vector2 to, bool isAxis)
    {
        canvas.DrawLine(from, to, isAxis ? AxisColor : GridColor);
    }

    public override void DrawWall(CanvasItem canvas, float radius)
    {
        canvas.DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, WallSegments, WallColor, 3, true);
        canvas.DrawArc(Vector2.Zero, radius + 10, 0, Mathf.Tau, WallSegments, WallColor with { A = 0.35f }, 2, true);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        canvas.DrawPolyline([.. outline, outline[0]], AsteroidColor, 2, true);
    }

    public override void DrawShip(CanvasItem canvas, float rotation)
    {
        var outline = ShipOutline();
        canvas.DrawPolyline([.. outline, outline[0]], ShipColor, 2, true);
    }

    public override void DrawSpeck(CanvasItem canvas, Vector2 position, Vector2 trail, bool near)
    {
        var color = near ? NearSpeckColor : FarSpeckColor;
        if (trail.Length() < 1)
        {
            canvas.DrawRect(new Rect2(position, Vector2.One * 1.5f), color);
            return;
        }

        canvas.DrawLine(position, position + trail, color, near ? 1.5f : 1f, true);
    }

    protected override void DrawArrow(CanvasItem canvas, Vector2 tip)
    {
        canvas.DrawLine(Vector2.Zero, tip, ArrowColor, 1.5f, true);
        var head = ArrowHead(tip, 10);
        canvas.DrawPolyline([.. head, head[0]], ArrowColor, 1.5f, true);
    }
}

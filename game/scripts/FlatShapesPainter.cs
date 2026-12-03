using Godot;

namespace DiscGalaxy.Game;

/// <summary>Flat shapes: filled shapes in a few solid colors on deep blue, dust as round dots with soft trails.</summary>
public sealed class FlatShapesPainter : StylePainter
{
    private static readonly Color GridColor = new(0.12f, 0.16f, 0.3f);

    private static readonly Color AxisColor = new(0.2f, 0.26f, 0.45f);

    private static readonly Color HullColor = new(1f, 0.6f, 0.2f);

    private static readonly Color CockpitColor = new(0.2f, 0.75f, 0.9f);

    private static readonly Color NearSpeckColor = new(0.75f, 0.8f, 0.95f);

    private static readonly Color FarSpeckColor = new(0.35f, 0.42f, 0.62f);

    private static readonly Color WallColor = new(0.9f, 0.3f, 0.45f);

    private static readonly Color AsteroidColor = new(0.45f, 0.42f, 0.5f);

    private static readonly Color ArrowColor = new(1f, 1f, 1f, 0.35f);

    public override Color Background => new(0.07f, 0.09f, 0.18f);

    public override void DrawGridLine(CanvasItem canvas, Vector2 from, Vector2 to, bool isAxis)
    {
        canvas.DrawLine(from, to, isAxis ? AxisColor : GridColor, isAxis ? 4 : 2);
    }

    public override void DrawWall(CanvasItem canvas, float radius)
    {
        canvas.DrawArc(Vector2.Zero, radius + 6, 0, Mathf.Tau, WallSegments, WallColor, 12);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        canvas.DrawColoredPolygon(outline, AsteroidColor);
    }

    public override void DrawShip(CanvasItem canvas, Vector2[] hull, float rotation)
    {
        canvas.DrawColoredPolygon(hull, HullColor);
        canvas.DrawColoredPolygon([new(10, 0), new(0, -4), new(0, 4)], CockpitColor);
    }

    public override void DrawSpeck(CanvasItem canvas, Vector2 position, Vector2 trail, bool near)
    {
        var color = near ? NearSpeckColor : FarSpeckColor;
        var radius = near ? 2.5f : 1.5f;
        if (trail.Length() >= 1)
        {
            canvas.DrawLine(position, position + trail, color with { A = 0.35f }, radius * 2);
        }

        canvas.DrawCircle(position, radius, color);
    }

    protected override void DrawArrow(CanvasItem canvas, Vector2 tip)
    {
        var head = ArrowHead(tip, 14);
        canvas.DrawLine(Vector2.Zero, (head[1] + head[2]) / 2, ArrowColor, 4);
        canvas.DrawColoredPolygon(head, ArrowColor);
    }
}

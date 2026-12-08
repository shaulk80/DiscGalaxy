using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The code-drawn layer of the sprite style (decision 0017), from the M5 spike's rich line art: what has no sprite
/// yet is drawn in code. Enemies and drones are filled hulls with panel lines, a cockpit and engine glow
/// (<see cref="HullArt"/>) when their sprite file is missing; the wall and the dust until M5 task 7; the sky is stars
/// (<see cref="StarBackdrop"/>) and the brightest colors bloom with Godot's 2D glow. The ship and asteroids are drawn
/// here only when their sprite file is missing. Rounds, beams, blasts and the other effects stay line art until M6.
/// </summary>
public abstract class RichLineArtPainter : LineArtPainter
{
    private const int DroneCorners = 6;

    private static readonly HullColors ShipHull = new(
        Fill: new Color(0.13f, 0.34f, 0.31f),
        Plate: new Color(0.22f, 0.5f, 0.44f),
        Panel: new Color(0.5f, 0.9f, 0.75f, 0.8f),
        Line: new Color(0.6f, 1.3f, 1f),
        Canopy: new Color(0.7f, 1.2f, 1.5f),
        Engine: new Color(0.9f, 1.3f, 1.8f));

    private static readonly HullColors EnemyHull = new(
        Fill: new Color(0.36f, 0.1f, 0.15f),
        Plate: new Color(0.5f, 0.16f, 0.22f),
        Panel: new Color(0.95f, 0.45f, 0.55f, 0.8f),
        Line: new Color(1.3f, 0.5f, 0.65f),
        Canopy: new Color(1.5f, 1.05f, 0.5f),
        Engine: new Color(1.8f, 0.8f, 0.35f));

    private static readonly Color DroneFill = new(0.25f, 0.14f, 0.05f);

    /// <summary>A drone's outline, and its hull ring in every style.</summary>
    protected static readonly Color DroneLine = new(1.4f, 0.85f, 0.3f);

    private static readonly Color DroneCore = new(2f, 1.2f, 0.4f);

    protected static readonly Color EnemyRing = new(1f, 0.4f, 0.55f);

    protected static readonly Color RepairRing = new(0.55f, 1f, 0.4f);

    private static readonly Color WallColor = new(1.6f, 0.45f, 0.7f);

    private static readonly Color NearSpeck = new(0.7f, 0.75f, 0.85f, 0.8f);

    private static readonly Color FarSpeck = new(0.4f, 0.45f, 0.6f, 0.6f);

    public override Color Background => new(0.01f, 0.012f, 0.03f);

    public override bool HasBackdrop => true;

    public override bool Glows => true;

    /// <summary>Stars alone, for a sky whose texture is missing.</summary>
    public override void DrawBackdrop(CanvasItem canvas, Vector2 center, float halfSize)
    {
        StarBackdrop.DrawStars(canvas, center, halfSize);
    }

    public override void DrawWall(CanvasItem canvas, float radius)
    {
        canvas.DrawArc(Vector2.Zero, radius + 12, 0, Mathf.Tau, WallSegments, WallColor with { A = 0.12f }, 24, true);
        canvas.DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, WallSegments, WallColor, 3, true);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        RockArt.Draw(canvas, outline);
    }

    public override void DrawShip(CanvasItem canvas, Vector2[] hull, float rotation, float condition, bool flashing)
    {
        HullArt.Draw(canvas, hull, Vector2.Right, ShipHull, flashing);
    }

    public override void DrawSpeck(CanvasItem canvas, Vector2 position, bool near)
    {
        canvas.DrawRect(new Rect2(position, Vector2.One * (near ? 1.5f : 1f)), near ? NearSpeck : FarSpeck);
    }

    public override void DrawEnemy(CanvasItem canvas, string kindId, Vector2[] outline, Vector2 center, float heading, float radius, float condition, bool flashing, bool repairing)
    {
        HullArt.Draw(canvas, outline, Vector2.Right.Rotated(heading), EnemyHull, flashing);
        DrawCondition(canvas, center, radius, condition, repairing ? RepairRing : EnemyRing);
    }

    public override void DrawDrone(CanvasItem canvas, Vector2 center, float radius, float condition, bool flashing, bool armed)
    {
        var corners = Enumerable.Range(0, DroneCorners)
            .Select(index => center + (Vector2.Right.Rotated(Mathf.Tau * index / DroneCorners) * radius))
            .ToArray();
        canvas.DrawColoredPolygon(corners, flashing ? Colors.White : DroneFill);
        canvas.DrawArc(center, radius * 0.6f, 0, Mathf.Tau, 24, DroneLine with { A = 0.5f }, 1, true);
        canvas.DrawCircle(center, radius * 0.25f, DroneCore);
        canvas.DrawPolyline([.. corners, corners[0]], DroneLine, 1.5f, true);
        DrawCondition(canvas, center, radius, condition, DroneLine);
    }
}

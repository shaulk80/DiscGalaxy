using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Pixel art imitation: everything is drawn from 3-px squares, the ship is a small bitmap that turns in
/// 16 steps, dust has no trails. A real pixel art pipeline (low-resolution render target) would come later.
/// </summary>
public sealed class PixelArtPainter : StylePainter
{
    private const float Pixel = 3;

    private const int RotationSteps = 16;

    /// <summary>The ship bitmap, nose to the right: h hull, c cockpit, e engine.</summary>
    private static readonly string[] ShipBitmap =
    [
        "ee..........",
        ".hhh........",
        ".hhhhh......",
        "e.hhhhhhhh..",
        "eehhhhhcchhh",
        "e.hhhhhhhh..",
        ".hhhhh......",
        ".hhh........",
        "ee..........",
    ];

    private static readonly Color GridColor = new(0.16f, 0.2f, 0.3f);

    private static readonly Color AxisColor = new(0.3f, 0.36f, 0.5f);

    private static readonly Color HullColor = new(0.95f, 0.55f, 0.25f);

    private static readonly Color CockpitColor = new(0.4f, 0.9f, 1f);

    private static readonly Color EngineColor = new(0.6f, 0.3f, 0.2f);

    private static readonly Color NearSpeckColor = new(0.9f, 0.9f, 0.8f);

    private static readonly Color FarSpeckColor = new(0.4f, 0.45f, 0.55f);

    private static readonly Color WallColor = new(1f, 0.4f, 0.5f);

    private static readonly Color AsteroidColor = new(0.55f, 0.5f, 0.45f);

    private static readonly Color ArrowColor = new(1f, 0.9f, 0.4f, 0.7f);

    public override Color Background => new(0.05f, 0.04f, 0.1f);

    public override void DrawGridLine(CanvasItem canvas, Vector2 from, Vector2 to, bool isAxis)
    {
        canvas.DrawDashedLine(from, to, isAxis ? AxisColor : GridColor, Pixel, Pixel * 2);
    }

    public override void DrawWall(CanvasItem canvas, float radius)
    {
        canvas.DrawArc(Vector2.Zero, radius + Pixel, 0, Mathf.Tau, WallSegments, WallColor, Pixel * 2);
    }

    public override void DrawAsteroid(CanvasItem canvas, Vector2[] outline)
    {
        canvas.DrawColoredPolygon(outline, AsteroidColor);
    }

    /// <summary>Draws its own bitmap, not the hull outline, so in this candidate style the drawn ship only roughly matches its collision shape.</summary>
    public override void DrawShip(CanvasItem canvas, Vector2[] hull, float rotation)
    {
        var step = Mathf.Tau / RotationSteps;
        var snapped = Mathf.Round(rotation / step) * step;
        canvas.DrawSetTransform(Vector2.Zero, snapped - rotation, Vector2.One);
        var origin = new Vector2(ShipBitmap[0].Length, ShipBitmap.Length) * (Pixel / -2);
        for (var row = 0; row < ShipBitmap.Length; row++)
        {
            for (var column = 0; column < ShipBitmap[row].Length; column++)
            {
                var color = ColorOf(ShipBitmap[row][column]);
                if (color is { } fill)
                {
                    canvas.DrawRect(new Rect2(origin + (new Vector2(column, row) * Pixel), Pixel, Pixel), fill);
                }
            }
        }

        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public override void DrawSpeck(CanvasItem canvas, Vector2 position, Vector2 trail, bool near)
    {
        var size = near ? Pixel * 2 : Pixel;
        var snapped = (position / Pixel).Floor() * Pixel;
        canvas.DrawRect(new Rect2(snapped, size, size), near ? NearSpeckColor : FarSpeckColor);
    }

    protected override void DrawArrow(CanvasItem canvas, Vector2 tip)
    {
        var dots = Mathf.FloorToInt(tip.Length() / (Pixel * 4));
        for (var dot = 1; dot <= dots; dot++)
        {
            var center = tip * ((float)dot / dots);
            var size = dot == dots ? Pixel * 2 : Pixel;
            canvas.DrawRect(new Rect2(center - (Vector2.One * size / 2), size, size), ArrowColor);
        }
    }

    private static Color? ColorOf(char code)
    {
        return code switch
        {
            'h' => HullColor,
            'c' => CockpitColor,
            'e' => EngineColor,
            _ => null,
        };
    }
}

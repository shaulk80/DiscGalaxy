using Godot;

namespace DiscGalaxy.Game;

/// <summary>A symbol drawn in one light color, for the fight list's tabs and the fights without ships of their own.</summary>
public partial class GlyphIcon : Control
{
    private const float LineWidth = 1.5f;

    private static readonly Color Ink = new(0.85f, 0.9f, 0.95f);

    /// <summary>A ship seen from above, nose up, in a box from -1 to 1.</summary>
    private static readonly Vector2[] Ship = [new(0, -1), new(0.8f, 0.9f), new(0, 0.45f), new(-0.8f, 0.9f)];

    private Glyph _glyph;

    /// <summary>Sets what to draw; call it before the icon enters the tree.</summary>
    /// <param name="size">The icon's width and height, in pixels.</param>
    public void Setup(Glyph glyph, float size)
    {
        _glyph = glyph;
        CustomMinimumSize = new Vector2(size, size);
    }

    public override void _Draw()
    {
        var center = Size / 2;
        var reach = (Mathf.Min(Size.X, Size.Y) / 2) - LineWidth;
        switch (_glyph)
        {
            case Glyph.Target:
                DrawTarget(center, reach);
                break;
            case Glyph.OneShip:
                DrawShip(center, reach);
                break;
            case Glyph.ManyShips:
                DrawShip(center + new Vector2(0, -reach * 0.45f), reach * 0.55f);
                DrawShip(center + new Vector2(-reach * 0.55f, reach * 0.5f), reach * 0.5f);
                DrawShip(center + new Vector2(reach * 0.55f, reach * 0.5f), reach * 0.5f);
                break;
            case Glyph.Die:
                DrawDie(center, reach);
                break;
            case Glyph.Sliders:
                DrawSliders(center, reach);
                break;
            default:
                GD.PushError($"GlyphIcon: nothing to draw for {_glyph}.");
                break;
        }
    }

    private void DrawTarget(Vector2 center, float reach)
    {
        DrawArc(center, reach, 0, Mathf.Tau, 32, Ink, LineWidth, true);
        DrawCircle(center, reach * 0.35f, Ink, true, -1, true);
    }

    private void DrawShip(Vector2 center, float reach)
    {
        var corners = new Vector2[Ship.Length];
        for (var corner = 0; corner < Ship.Length; corner++)
        {
            corners[corner] = center + (Ship[corner] * reach);
        }

        DrawColoredPolygon(corners, Ink);
    }

    private void DrawDie(Vector2 center, float reach)
    {
        var half = new Vector2(reach, reach) * 0.9f;
        DrawRect(new Rect2(center - half, half * 2), Ink, false, LineWidth);
        Vector2[] pips = [new(-0.45f, -0.45f), new(0.45f, -0.45f), Vector2.Zero, new(-0.45f, 0.45f), new(0.45f, 0.45f)];
        foreach (var pip in pips)
        {
            DrawCircle(center + (pip * reach), reach * 0.17f, Ink, true, -1, true);
        }
    }

    private void DrawSliders(Vector2 center, float reach)
    {
        float[] knobs = [-0.4f, 0.45f, -0.05f];
        for (var line = 0; line < knobs.Length; line++)
        {
            var middle = center + new Vector2(0, (line - 1) * reach * 0.65f);
            DrawLine(middle - new Vector2(reach, 0), middle + new Vector2(reach, 0), Ink, LineWidth);
            DrawCircle(middle + new Vector2(knobs[line] * reach, 0), reach * 0.24f, Ink, true, -1, true);
        }
    }
}

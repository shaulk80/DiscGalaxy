using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws an enemy's shield on the front of its hull (<see cref="HullShield"/>, decision 0026): a blue glow along the
/// shielded part of the outline, with a bright core line, that flares white for a moment after it took a hit. Colors
/// above 1 bloom with the 2D glow.
/// </summary>
public static class HullShieldArt
{
    private static readonly Color Glow = new(0.35f, 0.75f, 1.8f, 0.3f);

    private static readonly Color Core = new(0.8f, 1.5f, 2.6f);

    private static readonly Color FlashGlow = new(1.2f, 1.6f, 2.4f, 0.55f);

    private static readonly Color FlashCore = new(2.6f, 2.8f, 3.2f);

    public static void Draw(CanvasItem canvas, HullShield shield, bool flashing)
    {
        var edge = shield.Edge;
        if (edge.Length < 2)
        {
            return;
        }

        canvas.DrawPolyline(edge, flashing ? FlashGlow : Glow, flashing ? 12 : 8, true);
        canvas.DrawPolyline(edge, flashing ? FlashCore : Core, flashing ? 3 : 2, true);
    }
}

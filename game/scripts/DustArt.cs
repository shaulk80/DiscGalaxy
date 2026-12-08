using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a dust speck as a soft round grain, warm like rock dust or cool like ice, of its own size: the near ones
/// larger, brighter and with a faint halo, the far ones small and dim, so the two layers read as depth.
/// </summary>
public static class DustArt
{
    private static readonly Color Warm = new(0.85f, 0.75f, 0.62f);

    private static readonly Color Cool = new(0.62f, 0.72f, 0.9f);

    /// <param name="variety">From 0 to 1, fixed for the speck: its size, and its tint from another part of the same number.</param>
    public static void Draw(CanvasItem canvas, Vector2 position, bool near, float variety)
    {
        var tint = Warm.Lerp(Cool, Mathf.PosMod(variety * 7.31f, 1));
        if (!near)
        {
            canvas.DrawCircle(position, 0.6f + (0.5f * variety), tint with { A = 0.45f });
            return;
        }

        var radius = 0.9f + (1.2f * variety);
        canvas.DrawCircle(position, radius * 2.4f, tint with { A = 0.1f });
        canvas.DrawCircle(position, radius, tint with { A = 0.8f });
    }
}

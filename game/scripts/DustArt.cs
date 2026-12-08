using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a dust speck as a crisp grain, warm like rock dust or cool like ice: the near ones a little larger and
/// brighter, the far ones small and dim, so the two layers read as depth. No soft edge or halo: soft specks
/// smeared into a motion blur at full speed (owner's hand test, 2026-12-08).
/// </summary>
public static class DustArt
{
    private const float FarSize = 1f;

    private const float NearSize = 1.5f;

    /// <summary>How much larger the largest near speck is than the smallest, in pixels.</summary>
    private const float NearSizeSpread = 0.5f;

    private static readonly Color Warm = new(0.85f, 0.75f, 0.62f);

    private static readonly Color Cool = new(0.62f, 0.72f, 0.9f);

    /// <param name="variety">From 0 to 1, fixed for the speck: its size, and its tint from another part of the same number.</param>
    public static void Draw(CanvasItem canvas, Vector2 position, bool near, float variety)
    {
        var tint = Warm.Lerp(Cool, Mathf.PosMod(variety * 7.31f, 1));
        var size = near ? NearSize + (NearSizeSpread * variety) : FarSize;
        var color = tint with { A = near ? 0.8f : 0.6f };
        canvas.DrawRect(new Rect2(position, Vector2.One * size), color);
    }
}

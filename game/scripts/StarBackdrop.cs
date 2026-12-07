using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: the rich line art's backdrop, far behind the arena: a nebula and two layers of stars, each moving a
/// little with the camera, so the sky reads as deep and does not compete with the dust that shows speed. A few
/// stars are brighter than white, so they bloom with the 2D glow.
/// </summary>
public static class StarBackdrop
{
    /// <summary>Pixels of the arena one stretched nebula tile covers.</summary>
    private const float NebulaTile = 4096;

    private const float NebulaParallax = 0.05f;

    /// <summary>Stars with a brightness above this are the bright ones that bloom.</summary>
    private const float BrightFrom = 0.94f;

    private static readonly StarLayer[] Layers =
    [
        new(new DustLayout(CellSize: 110, PointsPerCell: 1, Seed: 101), Parallax: 0.08f, Size: 1.1f),
        new(new DustLayout(CellSize: 260, PointsPerCell: 1, Seed: 202), Parallax: 0.2f, Size: 1.6f),
    ];

    private static readonly Color StarColor = new(0.75f, 0.8f, 0.95f);

    private static readonly Color BrightStarColor = new(2.2f, 2.1f, 1.8f);

    public static void Draw(CanvasItem canvas, Vector2 center, float halfSize)
    {
        Draw(canvas, center, halfSize, NebulaTexture.Texture, NebulaTile, Colors.White);
    }

    /// <summary>
    /// The stars over another sky: a seamless texture, repeated every <paramref name="tile"/> pixels of the arena and
    /// multiplied by <paramref name="shade"/> (white keeps it as it is).
    /// </summary>
    public static void Draw(CanvasItem canvas, Vector2 center, float halfSize, Texture2D sky, float tile, Color shade)
    {
        DrawSky(canvas, center, halfSize, sky, tile, shade);
        foreach (var layer in Layers)
        {
            DrawStars(canvas, center, halfSize, layer);
        }
    }

    /// <summary>
    /// The sky texture over the view, placed as the parallax puts it: one rectangle whose texture repeats, so the
    /// seamless texture shows no edges (the canvas item must repeat its textures, <see cref="BackdropLayer"/>).
    /// </summary>
    private static void DrawSky(CanvasItem canvas, Vector2 center, float halfSize, Texture2D texture, float tile, Color shade)
    {
        var fieldCorner = (center * NebulaParallax) - (Vector2.One * halfSize);
        var view = new Rect2(center - (Vector2.One * halfSize), Vector2.One * halfSize * 2);
        var texelsPerPixel = texture.GetSize() / tile;
        canvas.DrawTextureRectRegion(texture, view, new Rect2(fieldCorner * texelsPerPixel, view.Size * texelsPerPixel), shade);
    }

    private static void DrawStars(CanvasItem canvas, Vector2 center, float halfSize, StarLayer layer)
    {
        var fieldCenter = center * layer.Parallax;
        var shift = center - fieldCenter;
        foreach (var point in DustField.PointsAround(new Vec2(fieldCenter.X, fieldCenter.Y), halfSize, layer.Layout))
        {
            var brightness = Brightness(point);
            var position = new Vector2((float)point.X, (float)point.Y) + shift;
            if (brightness > BrightFrom)
            {
                canvas.DrawCircle(position, layer.Size, BrightStarColor);
                continue;
            }

            canvas.DrawCircle(position, layer.Size * (0.5f + (0.5f * brightness)), StarColor with { A = 0.25f + (0.6f * brightness) });
        }
    }

    /// <summary>A brightness from 0 to 1 that follows from the star's place, so a star keeps it from frame to frame.</summary>
    private static float Brightness(Vec2 point)
    {
        var hash = Mathf.Sin((float)((point.X * 12.9898) + (point.Y * 78.233))) * 43758.547f;
        return hash - Mathf.Floor(hash);
    }
}

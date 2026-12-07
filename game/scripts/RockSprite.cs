using System;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: draws an asteroid with the rendered rock texture: its outline filled with rock, a part of the texture
/// that follows from the asteroid's place (so each rock looks different, and the same every fight), shaded from lit at
/// the upper left to dark at the lower right (asteroids do not turn), with a thin rim. Nothing lies outside the outline.
/// </summary>
public static class RockSprite
{
    /// <summary>Pixels of the arena one copy of the texture covers: one texel per pixel for the 512 px rock.</summary>
    private const float Tile = 512;

    /// <summary>Toward the light, in canvas directions (up is -Y).</summary>
    private static readonly Vector2 LightDirection = new Vector2(-0.6f, -0.8f).Normalized();

    private static readonly Color Shadow = new(0.35f, 0.33f, 0.32f);

    private static readonly Color Lit = new(1.1f, 1.05f, 1f);

    private static readonly Color Rim = new(0.55f, 0.5f, 0.42f, 0.8f);

    public static void Draw(CanvasItem canvas, Vector2[] outline, Texture2D rock)
    {
        var center = HullArt.Center(outline);
        var radius = outline.Max(corner => (corner - center).Length());
        var random = new Random(HashCode.Combine(Mathf.RoundToInt(center.X), Mathf.RoundToInt(center.Y)));
        var offset = new Vector2(random.NextSingle(), random.NextSingle());
        var shades = outline.Select(corner => Shadow.Lerp(Lit, 0.5f + (0.5f * (corner - center).Dot(LightDirection) / radius))).ToArray();
        var coordinates = outline.Select(corner => offset + ((corner - center) / Tile)).ToArray();
        canvas.DrawPolygon(outline, shades, coordinates, rock);
        canvas.DrawPolyline([.. outline, outline[0]], Rim, 1.5f, true);
    }
}

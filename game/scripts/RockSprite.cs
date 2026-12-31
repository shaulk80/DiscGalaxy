using System;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws an asteroid, or a planet, with the rendered rock texture: its outline filled with rock, a part of the texture that follows
/// from the asteroid's place (so each rock looks different, and the same every fight), shaded as a round body lit from
/// the upper left (asteroids do not turn): brightest a little toward the light, darkening to its far edge, with a rim
/// that catches the light on the lit side only. Nothing lies outside the outline.
/// </summary>
public static class RockSprite
{
    /// <summary>Pixels of the arena one copy of the texture covers: one texel per pixel for the 512 px rock.</summary>
    private const float Tile = 512;

    /// <summary>The light that reaches every part, and the share added on a face turned fully toward the light.</summary>
    private const float Ambient = 0.2f;

    private const float Diffuse = 0.95f;

    private const float RimWidth = 1.5f;

    /// <summary>The rings the body is shaded on, as shares of the way from its middle to the outline; the outer ones close, where the shade changes fastest.</summary>
    private static readonly float[] Rings = [0.5f, 0.8f, 0.95f, 1f];

    /// <summary>Toward the light: from the upper left (up is -Y) and above the arena.</summary>
    private static readonly Vector3 LightDirection = new Vector3(-0.36f, -0.48f, 0.8f).Normalized();

    private static readonly Color Rim = new(0.75f, 0.68f, 0.58f, 0.8f);

    /// <param name="tint">What the colors of the rock are multiplied by.</param>
    public static void Draw(CanvasItem canvas, Vector2[] outline, Texture2D rock, Color tint)
    {
        var center = HullArt.Center(outline);
        var random = new Random(HashCode.Combine(Mathf.RoundToInt(center.X), Mathf.RoundToInt(center.Y)));
        var offset = new Vector2(random.NextSingle(), random.NextSingle());
        var radius = outline.Average(corner => (corner - center).Length());
        var previous = RingPoint.Middle(center, offset, tint * Shade(Vector2.Zero, 0));
        var points = outline.Select(_ => previous).ToArray();
        foreach (var share in Rings)
        {
            var ring = outline.Select(corner => RingPoint.On(center, corner, share, offset, Tile, tint * Shade((corner - center) / radius, share))).ToArray();
            DrawBand(canvas, points, ring, rock);
            points = ring;
        }

        var rim = points.Select(point => Rim * new Color(point.Shade.R, point.Shade.G, point.Shade.B, 1)).ToArray();
        canvas.DrawPolylineColors([.. outline, outline[0]], [.. rim, rim[0]], RimWidth, true);
    }

    /// <summary>The band between two rings, one quad (or a triangle at the middle) per corner of the outline.</summary>
    private static void DrawBand(CanvasItem canvas, RingPoint[] inner, RingPoint[] outer, Texture2D rock)
    {
        for (var index = 0; index < outer.Length; index++)
        {
            var next = (index + 1) % outer.Length;
            RingPoint[] corners = inner[index] == inner[next] ? [inner[index], outer[index], outer[next]] : [inner[index], outer[index], outer[next], inner[next]];
            canvas.DrawPrimitive([.. corners.Select(point => point.Position)], [.. corners.Select(point => point.Shade)], [.. corners.Select(point => point.Coordinates)], rock);
        }
    }

    /// <summary>How lit a point of a round body is, from where it lies on the outline's direction and its share of the way out.</summary>
    private static Color Shade(Vector2 direction, float share)
    {
        var flat = direction.LimitLength(1) * share;
        var normal = new Vector3(flat.X, flat.Y, Mathf.Sqrt(Mathf.Max(0, 1 - flat.LengthSquared())));
        var light = Ambient + (Diffuse * Mathf.Max(0, normal.Dot(LightDirection)));
        return new Color(light, light * 0.97f, light * 0.94f);
    }
}

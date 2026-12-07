using System;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: draws an asteroid in the rich line art from its outline: a dark body with lighter layers toward the
/// light (from the upper left; asteroids do not turn), craters with a lit far wall, and a thin rim. Everything stays
/// within the outline, so the rock looks as large as it collides. The craters follow from the outline, so the same
/// asteroid looks the same every fight.
/// </summary>
public static class RockArt
{
    /// <summary>Toward the light, in canvas directions (up is -Y).</summary>
    private static readonly Vector2 LightDirection = new Vector2(-0.6f, -0.8f).Normalized();

    private static readonly Color Body = new(0.2f, 0.17f, 0.15f);

    private static readonly Color Lit = new(0.3f, 0.26f, 0.22f);

    private static readonly Color Highlight = new(0.4f, 0.35f, 0.29f);

    private static readonly Color CraterFloor = new(0.15f, 0.13f, 0.12f);

    private static readonly Color CraterShadow = new(0.1f, 0.09f, 0.08f);

    private static readonly Color Rim = new(0.55f, 0.5f, 0.42f);

    /// <summary>Each layer toward the light: its size as a share of the outline, and how far it moves toward the light as a share of the radius.</summary>
    private static readonly RockLayer[] Layers = [new(0.8f, 0.07f, Lit), new(0.5f, 0.25f, Highlight)];

    /// <summary>Craters lie within this share of the radius, rim included.</summary>
    private const float CraterField = 0.8f;

    /// <summary>Half the angle of a crater's lit far wall, in radians.</summary>
    private const float LitWallHalf = 1.2f;

    public static void Draw(CanvasItem canvas, Vector2[] outline)
    {
        var center = HullArt.Center(outline);
        var radius = outline.Average(corner => (corner - center).Length());
        canvas.DrawColoredPolygon(outline, Body);
        foreach (var layer in Layers)
        {
            var shift = LightDirection * radius * layer.Shift;
            canvas.DrawColoredPolygon([.. outline.Select(corner => center + shift + ((corner - center) * layer.Size))], layer.Color);
        }

        DrawCraters(canvas, center, radius);
        canvas.DrawPolyline([.. outline, outline[0]], Rim, 1.5f, true);
    }

    private static void DrawCraters(CanvasItem canvas, Vector2 center, float radius)
    {
        var random = new Random(HashCode.Combine(Mathf.RoundToInt(center.X), Mathf.RoundToInt(center.Y)));
        var count = 3 + Mathf.Min(4, (int)(radius / 40));
        var litWall = (-LightDirection).Angle();
        for (var index = 0; index < count; index++)
        {
            var size = radius * (0.07f + (0.1f * random.NextSingle()));
            var distance = (radius * CraterField - size) * Mathf.Sqrt(random.NextSingle());
            var spot = center + (Vector2.Right.Rotated(Mathf.Tau * random.NextSingle()) * distance);
            canvas.DrawCircle(spot, size, CraterFloor);
            canvas.DrawCircle(spot + (LightDirection * size * 0.25f), size * 0.75f, CraterShadow);
            canvas.DrawArc(spot, size, litWall - LitWallHalf, litWall + LitWallHalf, 12, Highlight, Mathf.Max(1, size * 0.2f), true);
        }
    }
}

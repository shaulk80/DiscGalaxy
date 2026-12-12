using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the arena's pickups in code, in the M5 style: a dark orb ringed in the color of the HUD bar it fills (cyan
/// for energy, green for repair), with its sign inside (a bolt, a cross), a slow pulse of glow around it and three
/// arcs turning on its rim, so it reads as something to fly into, not as a target. While it is away, a faint ring at
/// its spot fills clockwise from the top until it is back. Taking one flashes it and sends a ring out. Colors above 1
/// bloom with the 2D glow.
/// </summary>
public static class PickupArt
{
    /// <summary>Seconds the flash of a taken pickup lasts.</summary>
    public const double FlashSeconds = 0.45;

    private const float PulsesPerSecond = 0.8f;

    /// <summary>Radians a second the rim's arcs turn.</summary>
    private const float Spin = 1.2f;

    private const int RimArcs = 3;

    /// <summary>Share of each third of the rim that an arc covers.</summary>
    private const float ArcShare = 0.62f;

    private const float CoreShare = 0.62f;

    private static readonly Color EnergyGlow = new(0.6f, 1.5f, 2.2f);

    private static readonly Color RepairGlow = new(0.75f, 2f, 1.1f);

    private static readonly Color Body = new(0.02f, 0.05f, 0.08f, 0.85f);

    /// <summary>The bolt of an energy pickup at size 1: a zigzag from top right to bottom left.</summary>
    private static readonly Vector2[] Bolt = [new(0.2f, -1), new(-0.45f, 0.1f), new(0, 0.1f), new(-0.2f, 1), new(0.45f, -0.1f), new(0, -0.1f)];

    /// <param name="seconds">The arena's clock, for the pulse and the turning arcs; it stops in the tactical pause.</param>
    public static void Draw(CanvasItem canvas, Pickup pickup, float seconds)
    {
        var center = pickup.Shape.Center.ToGodot();
        var radius = (float)pickup.Shape.Radius;
        var color = ColorOf(pickup.Kind);
        if (!pickup.IsReady)
        {
            DrawReturn(canvas, center, radius, color, (float)pickup.Return);
            return;
        }

        var phase = SeedNoise.Unit(SeedNoise.At(center), 0) * Mathf.Tau;
        var pulse = 0.5f + (0.5f * Mathf.Sin((seconds * Mathf.Tau * PulsesPerSecond) + phase));
        SoftDisc.Draw(canvas, center, radius * (1.5f + (0.3f * pulse)), color with { A = 0.1f + (0.1f * pulse) });
        canvas.DrawCircle(center, radius * CoreShare, Body);
        canvas.DrawArc(center, radius * CoreShare, 0, Mathf.Tau, 32, color with { A = 0.7f }, 1.5f, true);
        for (var arc = 0; arc < RimArcs; arc++)
        {
            var from = (seconds * Spin) + phase + (arc * Mathf.Tau / RimArcs);
            canvas.DrawArc(center, radius, from, from + (Mathf.Tau / RimArcs * ArcShare), 12, color, 2, true);
        }

        DrawSign(canvas, center, radius * 0.4f, pickup.Kind, color.Lerp(Colors.White, 0.3f + (0.2f * pulse)));
    }

    public static void DrawFlash(CanvasItem canvas, PickupFlash flash)
    {
        var progress = Mathf.Clamp(flash.Progress, 0, 1);
        var fade = 1 - progress;
        var color = ColorOf(flash.Kind);
        var ring = flash.Radius * (1 + (2 * (1 - (fade * fade))));
        canvas.DrawArc(flash.Position, ring, 0, Mathf.Tau, 40, color with { A = fade }, 1 + (3 * fade), true);
        SoftDisc.Draw(canvas, flash.Position, flash.Radius * (1 + progress), color.Lerp(Colors.White, 0.5f) with { A = fade * fade });
    }

    /// <summary>A faint ring where the pickup lies, and over it an arc from the top, clockwise, as far as it is on its way back.</summary>
    private static void DrawReturn(CanvasItem canvas, Vector2 center, float radius, Color color, float progress)
    {
        canvas.DrawArc(center, radius, 0, Mathf.Tau, 32, color with { A = 0.12f }, 1, true);
        if (progress <= 0)
        {
            return;
        }

        var top = -Mathf.Pi / 2;
        canvas.DrawArc(center, radius, top, top + (Mathf.Tau * progress), 32, color with { A = 0.25f + (0.35f * progress) }, 1.5f, true);
    }

    private static void DrawSign(CanvasItem canvas, Vector2 center, float size, PickupKind kind, Color color)
    {
        if (kind == PickupKind.Energy)
        {
            var corners = new Vector2[Bolt.Length];
            for (var index = 0; index < Bolt.Length; index++)
            {
                corners[index] = center + (Bolt[index] * size);
            }

            canvas.DrawColoredPolygon(corners, color);
            return;
        }

        var arm = size * 0.32f;
        canvas.DrawRect(new Rect2(center.X - size, center.Y - arm, size * 2, arm * 2), color);
        canvas.DrawRect(new Rect2(center.X - arm, center.Y - size, arm * 2, size * 2), color);
    }

    private static Color ColorOf(PickupKind kind)
    {
        return kind == PickupKind.Repair ? RepairGlow : EnergyGlow;
    }
}

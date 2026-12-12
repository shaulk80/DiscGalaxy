using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the exit portal in code, in the M5 style, in violet, a color nothing else in the arena uses. Closed, it is a
/// dark disc with a faint rim, a ring that fills clockwise from the top as its countdown runs and the seconds left in
/// the middle. Open, it glows and pulses, with arms swirling inward along its rim. While the ship charges, the arms
/// spin faster and an inner ring fills with the charge. The jump is a white flash with a ring that falls inward.
/// Colors above 1 bloom with the 2D glow.
/// </summary>
public static class PortalArt
{
    /// <summary>Seconds the jump's flash lasts.</summary>
    public const double JumpSeconds = 0.7;

    private const int Arms = 5;

    /// <summary>Radians a second the arms turn while open, and while charging.</summary>
    private const float Spin = 0.9f;

    private const float ChargeSpin = 4f;

    private const float PulsesPerSecond = 0.6f;

    private const int CountdownSize = 26;

    private static readonly Color Glow = new(1.5f, 0.75f, 2.4f);

    private static readonly Color Closed = new(0.55f, 0.4f, 0.8f);

    private static readonly Color Body = new(0.03f, 0.01f, 0.07f, 0.9f);

    /// <param name="seconds">The arena's clock, for the pulse and the arms; it stops in the tactical pause.</param>
    public static void Draw(CanvasItem canvas, Portal portal, float seconds)
    {
        var center = portal.Shape.Center.ToGodot();
        var radius = (float)portal.Shape.Radius;
        canvas.DrawCircle(center, radius, Body);
        if (!portal.IsOpen)
        {
            DrawClosed(canvas, center, radius, portal);
            return;
        }

        var charge = (float)portal.ChargeFraction;
        var pulse = 0.5f + (0.5f * Mathf.Sin(seconds * Mathf.Tau * PulsesPerSecond));
        SoftDisc.Draw(canvas, center, radius * (1.6f + (0.2f * pulse)), Glow with { A = 0.12f + (0.08f * pulse) + (0.2f * charge) });
        DrawArms(canvas, center, radius, seconds * Mathf.Lerp(Spin, ChargeSpin, charge), 0.6f + (0.4f * charge));
        canvas.DrawArc(center, radius, 0, Mathf.Tau, 48, Glow, 2.5f, true);
        if (portal.IsCharging)
        {
            var top = -Mathf.Pi / 2;
            canvas.DrawArc(center, radius * 0.45f, top, top + (Mathf.Tau * charge), 32, Glow.Lerp(Colors.White, 0.4f), 4, true);
        }
    }

    /// <param name="progress">0 at the jump, 1 when the flash is gone.</param>
    public static void DrawJump(CanvasItem canvas, Vector2 center, float radius, float progress)
    {
        var fade = 1 - Mathf.Clamp(progress, 0, 1);
        SoftDisc.Draw(canvas, center, radius * (0.6f + (1.4f * fade)), Glow.Lerp(Colors.White, 0.6f) with { A = fade });
        canvas.DrawArc(center, radius * (0.2f + (1.6f * fade)), 0, Mathf.Tau, 48, Glow with { A = fade }, 1 + (4 * fade), true);
    }

    /// <summary>A faint rim, the countdown ring from the top, clockwise, and the time left in the middle.</summary>
    private static void DrawClosed(CanvasItem canvas, Vector2 center, float radius, Portal portal)
    {
        canvas.DrawArc(center, radius, 0, Mathf.Tau, 48, Closed with { A = 0.35f }, 1.5f, true);
        var opening = (float)portal.Opening;
        if (opening > 0)
        {
            var top = -Mathf.Pi / 2;
            canvas.DrawArc(center, radius, top, top + (Mathf.Tau * opening), 48, Closed with { A = 0.5f + (0.4f * opening) }, 2.5f, true);
        }

        var font = ThemeDB.FallbackFont;
        var text = ScreenTexts.Countdown(portal.Wait);
        var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, CountdownSize);
        var baseline = center + new Vector2(-size.X / 2, font.GetAscent(CountdownSize) - (size.Y / 2));
        canvas.DrawString(font, baseline, text, HorizontalAlignment.Left, -1, CountdownSize, Closed);
    }

    /// <summary>Arms that curl from the rim toward the middle, turned by the given angle.</summary>
    private static void DrawArms(CanvasItem canvas, Vector2 center, float radius, float turn, float strength)
    {
        const int points = 10;
        for (var arm = 0; arm < Arms; arm++)
        {
            var start = turn + (arm * Mathf.Tau / Arms);
            var curve = new Vector2[points];
            for (var index = 0; index < points; index++)
            {
                var along = index / (float)(points - 1);
                var angle = start + (along * 1.8f);
                curve[index] = center + (Vector2.Right.Rotated(angle) * radius * (0.95f - (0.75f * along)));
            }

            canvas.DrawPolyline(curve, Glow with { A = strength }, 2, true);
        }
    }
}

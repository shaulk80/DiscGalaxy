using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a hit on a shield (<see cref="ShieldRipple"/>): a hot spot where it struck and a blue glow that runs along
/// the shield to both sides, brightest at the hit, with a faint echo just outside. On the player's ring it runs round
/// the ring; on an enemy's shielded hull (<see cref="HullShield"/>) it runs along the outline and stops at the ends of
/// the shielded part. Colors above 1 bloom with the 2D glow.
/// </summary>
public static class RippleArt
{
    /// <summary>Radians the ripple has run to each side when it is gone.</summary>
    private const float MaxSpan = 0.9f;

    /// <summary>Layers of the glow along the shield, each shorter and on top of the last, so it is brightest at the hit.</summary>
    private const int Layers = 3;

    /// <summary>Pixels the echo runs out from the shield.</summary>
    private const float EchoReach = 12;

    /// <summary>The echo's share of the ripple's span.</summary>
    private const float EchoSpan = 0.6f;

    private static readonly Color Glow = new(0.45f, 0.9f, 1.8f);

    private static readonly Color Core = new(2f, 2.6f, 3.2f);

    /// <summary>Hotter than <see cref="Glow"/>, so a ripple reads over the shielded hull's own blue glow.</summary>
    private static readonly Color HullGlow = new(1.3f, 1.9f, 3f);

    /// <summary>On the player's shield ring.</summary>
    public static void Draw(CanvasItem canvas, ShieldRing ring, ShieldRipple ripple)
    {
        var progress = Progress(ripple);
        var fade = 1 - progress;
        var angle = ring.Heading + ripple.Angle;
        var span = Span(progress);
        var width = Width(fade);
        for (var layer = 1; layer <= Layers; layer++)
        {
            var reach = span * layer / Layers;
            var arc = new RingArc(ring.Center, ring.Radius - width, ring.Radius + width, angle - reach, angle + reach);
            RingBand.Draw(canvas, arc, Glow with { A = 0.45f * fade }, Glow with { A = 0.45f * fade });
        }

        var echo = ring.Radius + (EchoReach * progress);
        var echoArc = new RingArc(ring.Center, echo, echo + 1.5f, angle - (span * EchoSpan), angle + (span * EchoSpan));
        RingBand.Draw(canvas, echoArc, Glow with { A = 0.5f * fade }, Glow with { A = 0 });
        var spot = ring.Center + (Vector2.Right.Rotated(angle) * ring.Radius);
        canvas.DrawCircle(spot, 2 + (4 * fade * fade), Core with { A = fade });
    }

    /// <summary>On an enemy's shielded hull.</summary>
    public static void DrawOnHull(CanvasItem canvas, HullShield shield, ShieldRipple ripple)
    {
        var progress = Progress(ripple);
        var fade = 1 - progress;
        var span = Span(progress);
        var width = Width(fade);
        for (var layer = 1; layer <= Layers; layer++)
        {
            var reach = span * layer / Layers;
            DrawLine(canvas, shield.Between(ripple.Angle - reach, ripple.Angle + reach), HullGlow with { A = 0.5f * fade }, 2 * width);
        }

        var echo = shield.Between(ripple.Angle - (span * EchoSpan), ripple.Angle + (span * EchoSpan));
        var push = EchoReach * progress;
        DrawLine(canvas, [.. echo.Select(point => point + ((point - shield.Center).Normalized() * push))], HullGlow with { A = 0.5f * fade }, 1.5f);
        canvas.DrawCircle(shield.At(ripple.Angle), 2 + (4 * fade * fade), Core with { A = fade });
    }

    private static void DrawLine(CanvasItem canvas, Vector2[] points, Color color, float width)
    {
        if (points.Length > 1)
        {
            canvas.DrawPolyline(points, color, width, true);
        }
    }

    private static float Progress(ShieldRipple ripple)
    {
        return Mathf.Clamp(ripple.Progress, 0, 1);
    }

    /// <summary>Radians the ripple has run to each side: short at the hit, out to the full span as it fades.</summary>
    private static float Span(float progress)
    {
        return 0.15f + ((MaxSpan - 0.15f) * Mathf.Sqrt(progress));
    }

    /// <summary>Pixels to each side of the shield line: wide at the hit, thin as it fades.</summary>
    private static float Width(float fade)
    {
        return 1.5f + (3.5f * fade);
    }
}

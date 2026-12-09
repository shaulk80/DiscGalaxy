using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a hit on a shield (<see cref="ShieldRipple"/>): a hot spot where it struck and a glow that runs along the
/// shield to both sides, brightest at the hit, staying within the shield's arc, with a faint echo just outside; blue
/// on the player's ring, pink on an enemy's front shield. Colors above 1 bloom with the 2D glow.
/// </summary>
public static class RippleArt
{
    /// <summary>Radians the ripple has run to each side when it is gone.</summary>
    private const float MaxSpan = 0.9f;

    /// <summary>Layers of the glow along the shield, each shorter and on top of the last, so it is brightest at the hit.</summary>
    private const int Layers = 3;

    /// <summary>Pixels the echo runs out from the shield.</summary>
    private const float EchoReach = 12;

    private static readonly Color PlayerGlow = new(0.45f, 0.9f, 1.8f);

    private static readonly Color PlayerCore = new(2f, 2.6f, 3.2f);

    private static readonly Color HostileGlow = new(1.7f, 0.6f, 1.1f);

    private static readonly Color HostileCore = new(3f, 2.1f, 2.5f);

    public static void Draw(CanvasItem canvas, ShieldRing ring, ShieldRipple ripple)
    {
        var progress = Mathf.Clamp(ripple.Progress, 0, 1);
        var fade = 1 - progress;
        var glow = ring.Hostile ? HostileGlow : PlayerGlow;
        var core = ring.Hostile ? HostileCore : PlayerCore;
        var angle = ring.Heading + ripple.Angle;
        var span = 0.15f + ((MaxSpan - 0.15f) * Mathf.Sqrt(progress));
        var width = 1.5f + (3.5f * fade);
        for (var layer = 1; layer <= Layers; layer++)
        {
            var reach = span * layer / Layers;
            var arc = Clipped(ring, angle - reach, angle + reach, ring.Radius - width, ring.Radius + width);
            RingBand.Draw(canvas, arc, glow with { A = 0.45f * fade }, glow with { A = 0.45f * fade });
        }

        var echo = ring.Radius + (EchoReach * progress);
        var echoArc = Clipped(ring, angle - (span * 0.6f), angle + (span * 0.6f), echo, echo + 1.5f);
        RingBand.Draw(canvas, echoArc, glow with { A = 0.5f * fade }, glow with { A = 0 });
        var spot = ring.Center + (Vector2.Right.Rotated(angle) * ring.Radius);
        canvas.DrawCircle(spot, 2 + (4 * fade * fade), core with { A = fade });
    }

    /// <summary>The band from one angle to the other, cut to the shield's arc unless the shield is a whole ring.</summary>
    private static RingArc Clipped(ShieldRing ring, float from, float to, float inner, float outer)
    {
        if (ring.HalfAngle >= Mathf.Pi)
        {
            return new RingArc(ring.Center, inner, outer, from, to);
        }

        var start = Mathf.Max(from, ring.Heading - ring.HalfAngle);
        var end = Mathf.Min(to, ring.Heading + ring.HalfAngle);
        return new RingArc(ring.Center, inner, outer, start, end);
    }
}

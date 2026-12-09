using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a beam: a white-hot core inside a blue band and a wide soft glow whose width flickers, with a bright
/// emitter at the muzzle. Where something stopped it, it burns: a hot spot with an orange halo and sparks thrown
/// back off the surface; at the end of its range with nothing in the way, it narrows and fades out instead.
/// </summary>
public static class BeamArt
{
    /// <summary>Pixels over which a beam that hit nothing fades out, at most; a short beam fades over its last third.</summary>
    private const float FadeLength = 70;

    private const float GlowHalfWidth = 7;

    private const float BandHalfWidth = 2.6f;

    private const float CoreHalfWidth = 0.9f;

    private const float BurnHalo = 12;

    private const float BurnOuterHalo = 22;

    private const float BurnSpot = 5;

    private const int BurnSparks = 5;

    /// <summary>How widely the sparks spread around the way back along the beam, in radians.</summary>
    private const float SparkSpread = 2.6f;

    private const ulong GlowSalt = 0xBEA0;

    private const ulong BurnSalt = 0xB0F0;

    private static readonly Color Glow = new(0.35f, 0.7f, 1f, 0.22f);

    private static readonly Color Band = new(0.6f, 1.1f, 1.8f, 0.85f);

    private static readonly Color Core = new(2.2f, 2.7f, 3.2f);

    private static readonly Color BurnGlow = new(1f, 0.55f, 0.2f, 0.3f);

    private static readonly Color BurnCore = new(3f, 2.2f, 1.4f);

    private static readonly Color SparkTail = new(1.4f, 0.9f, 0.3f, 0);

    /// <param name="from">The muzzle.</param>
    /// <param name="stopped">True when something stopped the beam at <paramref name="to"/>, so it burns there.</param>
    public static void Draw(CanvasItem canvas, Vector2 from, Vector2 to, bool stopped)
    {
        var length = from.DistanceTo(to);
        if (length <= 0)
        {
            return;
        }

        var forward = (to - from) / length;
        var glow = 0.8f + (0.4f * GlowStroke.Flicker(GlowSalt));
        if (stopped)
        {
            DrawBody(canvas, from, to, new BeamEnds(glow, glow, 1, 1));
            DrawBurn(canvas, to, forward);
        }
        else
        {
            var fadeStart = to - (forward * Mathf.Min(FadeLength, length / 3));
            DrawBody(canvas, from, fadeStart, new BeamEnds(glow, glow, 1, 1));
            DrawBody(canvas, fadeStart, to, new BeamEnds(glow, glow * 0.4f, 1, 0));
        }

        canvas.DrawCircle(from, BandHalfWidth * 1.8f, Band);
        canvas.DrawCircle(from, CoreHalfWidth * 2.2f, Core);
    }

    /// <summary>The three layers of the beam between two points, each end with its own glow width and strength.</summary>
    private static void DrawBody(CanvasItem canvas, Vector2 from, Vector2 to, BeamEnds ends)
    {
        GlowStroke.Draw(canvas, from, to, GlowHalfWidth * ends.FromGlow, GlowHalfWidth * ends.ToGlow, Faded(Glow, ends.FromStrength), Faded(Glow, ends.ToStrength));
        GlowStroke.Draw(canvas, from, to, BandHalfWidth, BandHalfWidth * Mathf.Max(ends.ToStrength, 0.3f), Faded(Band, ends.FromStrength), Faded(Band, ends.ToStrength));
        GlowStroke.Draw(canvas, from, to, CoreHalfWidth, CoreHalfWidth * Mathf.Max(ends.ToStrength, 0.4f), Faded(Core, ends.FromStrength), Faded(Core, ends.ToStrength));
    }

    /// <summary>The burn where the beam stopped: a hot spot, a flickering halo and sparks thrown back toward the muzzle's side.</summary>
    private static void DrawBurn(CanvasItem canvas, Vector2 spot, Vector2 forward)
    {
        var flare = 0.85f + (0.3f * GlowStroke.Flicker(BurnSalt));
        canvas.DrawCircle(spot, BurnOuterHalo * flare, BurnGlow with { A = 0.1f });
        canvas.DrawCircle(spot, BurnHalo * flare, BurnGlow);
        for (var index = 0; index < BurnSparks; index++)
        {
            var salt = BurnSalt + (ulong)index + 1;
            var turn = (GlowStroke.Flicker(salt) - 0.5f) * SparkSpread;
            var reach = 10 + (16 * GlowStroke.Flicker(salt * 31));
            var tip = spot - (forward.Rotated(turn) * reach);
            GlowStroke.Draw(canvas, spot, tip, 1.2f, 0, BurnCore, SparkTail);
        }

        canvas.DrawCircle(spot, BurnSpot, BurnCore);
    }

    private static Color Faded(Color color, float strength)
    {
        return color with { A = color.A * strength };
    }
}

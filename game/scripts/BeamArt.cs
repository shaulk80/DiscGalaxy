using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a beam: a white-hot core inside a blue band and a wide soft glow whose width flickers, with a bright
/// emitter at the muzzle. Where something stopped it, it burns: a hot spot with an orange halo and sparks thrown
/// back off the surface; at the end of its range with nothing in the way, it narrows and fades out instead. A pulse
/// (decision 0037) flares thicker than a held beam and thins and fades over its moment.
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

    /// <summary>A fresh pulse's width as a share of a held beam's.</summary>
    private const float PulseFlare = 1.7f;

    /// <summary>A pulse's width as a share of a held beam's when it is gone.</summary>
    private const float PulseThinnest = 0.4f;

    private const ulong GlowSalt = 0xBEA0;

    private const ulong BurnSalt = 0xB0F0;

    private static readonly Color Glow = new(0.35f, 0.7f, 1f, 0.22f);

    private static readonly Color Band = new(0.6f, 1.1f, 1.8f, 0.85f);

    private static readonly Color Core = new(2.2f, 2.7f, 3.2f);

    private static readonly Color BurnGlow = new(1f, 0.55f, 0.2f, 0.3f);

    private static readonly Color BurnCore = new(3f, 2.2f, 1.4f);

    private static readonly Color SparkTail = new(1.4f, 0.9f, 0.3f, 0);

    public static void Draw(CanvasItem canvas, BeamView beam)
    {
        var from = beam.From;
        var to = beam.To;
        var length = from.DistanceTo(to);
        if (length <= 0)
        {
            return;
        }

        var forward = (to - from) / length;
        var glow = 0.8f + (0.4f * GlowStroke.Flicker(GlowSalt));
        var thick = beam.Pulse ? Mathf.Lerp(PulseThinnest, PulseFlare, beam.Strength) : 1;
        var strength = beam.Strength;
        if (beam.Stopped)
        {
            DrawBody(canvas, from, to, new BeamEnds(glow, glow, strength, strength), thick);
            DrawBurn(canvas, to, forward, strength);
        }
        else
        {
            var fadeStart = to - (forward * Mathf.Min(FadeLength, length / 3));
            DrawBody(canvas, from, fadeStart, new BeamEnds(glow, glow, strength, strength), thick);
            DrawBody(canvas, fadeStart, to, new BeamEnds(glow, glow * 0.4f, strength, 0), thick);
        }

        canvas.DrawCircle(from, BandHalfWidth * 1.8f * thick, Faded(Band, strength));
        canvas.DrawCircle(from, CoreHalfWidth * 2.2f * thick, Faded(Core, strength));
    }

    /// <summary>The burn where a beam stops or touches a target: a hot spot, a flickering halo and sparks thrown back toward the muzzle's side.</summary>
    /// <param name="forward">Unit vector along the beam, toward the spot.</param>
    /// <param name="strength">1 for a held beam, less as a pulse fades.</param>
    public static void DrawBurn(CanvasItem canvas, Vector2 spot, Vector2 forward, float strength)
    {
        var flare = 0.85f + (0.3f * GlowStroke.Flicker(BurnSalt));
        canvas.DrawCircle(spot, BurnOuterHalo * flare, BurnGlow with { A = 0.1f * strength });
        canvas.DrawCircle(spot, BurnHalo * flare, Faded(BurnGlow, strength));
        for (var index = 0; index < BurnSparks; index++)
        {
            var salt = BurnSalt + (ulong)index + 1;
            var turn = (GlowStroke.Flicker(salt) - 0.5f) * SparkSpread;
            var reach = 10 + (16 * GlowStroke.Flicker(salt * 31));
            var tip = spot - (forward.Rotated(turn) * reach);
            GlowStroke.Draw(canvas, spot, tip, 1.2f, 0, Faded(BurnCore, strength), SparkTail);
        }

        canvas.DrawCircle(spot, BurnSpot, Faded(BurnCore, strength));
    }

    /// <summary>The three layers of the beam between two points, each end with its own glow width and strength.</summary>
    /// <param name="thick">The widths as a share of a held beam's.</param>
    private static void DrawBody(CanvasItem canvas, Vector2 from, Vector2 to, BeamEnds ends, float thick)
    {
        GlowStroke.Draw(canvas, from, to, GlowHalfWidth * ends.FromGlow * thick, GlowHalfWidth * ends.ToGlow * thick, Faded(Glow, ends.FromStrength), Faded(Glow, ends.ToStrength));
        GlowStroke.Draw(canvas, from, to, BandHalfWidth * thick, BandHalfWidth * thick * Mathf.Max(ends.ToStrength, 0.3f), Faded(Band, ends.FromStrength), Faded(Band, ends.ToStrength));
        GlowStroke.Draw(canvas, from, to, CoreHalfWidth * thick, CoreHalfWidth * thick * Mathf.Max(ends.ToStrength, 0.4f), Faded(Core, ends.FromStrength), Faded(Core, ends.ToStrength));
    }

    private static Color Faded(Color color, float strength)
    {
        return color with { A = color.A * strength };
    }
}

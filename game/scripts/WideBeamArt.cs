using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a wide beam (decision 0037): a broad band of soft light as wide as the strip it burns, brightest along its
/// middle and fading toward faint lines that mark the strip's edges, so the player can read how wide it hits; it opens
/// from the muzzle within a short throat, with flickering streaks running along it and a bright line down its middle.
/// Each target it touches burns where the strip meets it (<see cref="BeamArt.DrawBurn"/>); where cover stopped it, it
/// ends in a burn line across the strip; at the end of its range it fades out. All the band is one draw call.
/// </summary>
public static class WideBeamArt
{
    /// <summary>Pixels from the muzzle over which the band opens to its full width.</summary>
    private const float Throat = 40;

    /// <summary>Share of the band's length over which it fades at the end of its range.</summary>
    private const float FadeShare = 0.3f;

    /// <summary>Half width at the muzzle, before the band opens.</summary>
    private const float MuzzleHalfWidth = 4;

    private const int Streaks = 6;

    private const ulong StreakSalt = 0xB1DE;

    /// <summary>The two sides of the middle line.</summary>
    private static readonly float[] Sides = [1, -1];

    private static readonly Color Haze = new(0.4f, 0.7f, 1f, 0.28f);

    private static readonly Color Band = new(0.7f, 1.1f, 1.7f, 0.4f);

    private static readonly Color EdgeLine = new(0.6f, 0.9f, 1.4f, 0.3f);

    private static readonly Color Streak = new(1f, 1.6f, 2.2f, 0.5f);

    private static readonly Color Core = new(1.8f, 2.4f, 3f, 0.9f);

    private static readonly Color StopLine = new(2.2f, 1.8f, 1.2f, 0.7f);

    public static void Draw(CanvasItem canvas, BeamView beam)
    {
        var length = beam.From.DistanceTo(beam.To);
        if (length <= Throat)
        {
            return;
        }

        var forward = (beam.To - beam.From) / length;
        var side = forward.Orthogonal();
        var band = new WideBeamBand(beam, beam.From + (forward * Throat), beam.Stopped ? beam.To : beam.To - (forward * (length * FadeShare)));
        var half = beam.HalfWidth;
        var breath = 0.92f + (0.16f * GlowStroke.Flicker(StreakSalt));
        var batch = new TriangleBatch();
        Soft(batch, band, half * 1.1f * breath, Haze);
        Soft(batch, band, half * 0.45f, Band);
        Line(batch, band, side * half, EdgeLine);
        Line(batch, band, side * -half, EdgeLine);
        for (var index = 0; index < Streaks; index++)
        {
            var salt = StreakSalt + (ulong)index + 1;
            var offset = side * ((GlowStroke.Flicker(salt) - 0.5f) * 1.5f * half);
            var start = band.Open + (forward * (GlowStroke.Flicker(salt * 7) * (length - Throat) * 0.5f));
            GlowStroke.Add(batch, start + offset, band.Fade + offset, 0.8f, 0.3f, Streak, Streak with { A = 0 });
        }

        GlowStroke.Add(batch, beam.From, band.Fade, 1.2f, 1.2f, Core, Core);
        if (beam.Stopped)
        {
            GlowStroke.Add(batch, beam.To + (side * half), beam.To - (side * half), 2, 2, StopLine, StopLine);
        }
        else
        {
            GlowStroke.Add(batch, band.Fade, beam.To, 1.2f, 0.4f, Core, Core with { A = 0 });
        }

        batch.Draw(canvas);
        foreach (var burn in beam.Burns)
        {
            BeamArt.DrawBurn(canvas, burn, forward, 1);
        }

        canvas.DrawCircle(beam.From, MuzzleHalfWidth, Core);
    }

    /// <summary>A layer of soft light, brightest on the middle line and clear at its edges: the throat, the body and the fading end.</summary>
    private static void Soft(TriangleBatch batch, WideBeamBand band, float half, Color color)
    {
        var clear = color with { A = 0 };
        AddSoft(batch, band.Beam.From, band.Open, Mathf.Min(MuzzleHalfWidth, half), half, color, color);
        AddSoft(batch, band.Open, band.Fade, half, half, color, color);
        if (!band.Beam.Stopped)
        {
            AddSoft(batch, band.Fade, band.Beam.To, half, half * 0.7f, color, clear);
        }
    }

    /// <summary>A faint line along the strip's edge, from where the band is fully open to where it ends or fades.</summary>
    private static void Line(TriangleBatch batch, WideBeamBand band, Vector2 offset, Color color)
    {
        GlowStroke.Add(batch, band.Open + offset, band.Fade + offset, 0.7f, 0.7f, color, color);
        if (!band.Beam.Stopped)
        {
            GlowStroke.Add(batch, band.Fade + offset, band.Beam.To + (offset * 0.7f), 0.7f, 0.7f, color, color with { A = 0 });
        }
    }

    /// <summary>Two quads from the middle line out to each edge, the color running from full on the line to clear at the edge.</summary>
    private static void AddSoft(TriangleBatch batch, Vector2 from, Vector2 to, float fromHalf, float toHalf, Color fromColor, Color toColor)
    {
        var side = (to - from).Normalized().Orthogonal();
        foreach (var sign in Sides)
        {
            var outFrom = from + (side * (fromHalf * sign));
            var outTo = to + (side * (toHalf * sign));
            batch.AddQuad(from, to, outTo, outFrom, fromColor, toColor, toColor with { A = 0 }, fromColor with { A = 0 });
        }
    }
}

using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a beam between two enemies (decision 0057): a thin red line that brightens while it warns, then a broad
/// flickering beam with a white-hot core and a bright disc at each end while it burns. Thick means it hurts: with an
/// asteroid in it, only the thin line runs from each end to the rock. Its color is that of the hostile shots
/// (<see cref="ShotColors.Hostile"/>); widths and strengths are in game/data/art/crossbeam.json (<see cref="CrossbeamLook"/>).
/// </summary>
public static class CrossbeamArt
{
    private const ulong FlickerSalt = 0xC405;

    public static void Draw(CanvasItem canvas, Crossbeam beam)
    {
        var look = ArtStore.Current.Crossbeam;
        var from = beam.Line.From.ToGodot();
        var to = beam.Line.To.ToGodot();
        var batch = new TriangleBatch();
        if (beam.IsBurning)
        {
            AddBeam(batch, look, from, to);
        }
        else if (beam.Cover is { } cover)
        {
            AddWarning(batch, look.Warning, from, cover.From.ToGodot(), beam.Warning);
            AddWarning(batch, look.Warning, to, cover.To.ToGodot(), beam.Warning);
        }
        else
        {
            AddWarning(batch, look.Warning, from, to, beam.Warning);
        }

        batch.Draw(canvas);
    }

    private static void AddWarning(TriangleBatch batch, CrossbeamWarningLook look, Vector2 from, Vector2 to, double warning)
    {
        var strength = Mathf.Lerp(look.StrengthAtStart, look.StrengthAtBurn, warning);
        var color = ShotColors.Hostile.Glow with { A = (float)strength };
        var half = (float)look.Width / 2;
        GlowStroke.Add(batch, from, to, half, half, color, color);
    }

    private static void AddBeam(TriangleBatch batch, CrossbeamLook look, Vector2 from, Vector2 to)
    {
        var flicker = 1 + ((float)look.Flicker * (GlowStroke.Flicker(FlickerSalt) - 0.5f));
        var glow = ShotColors.Hostile.Glow with { A = (float)look.Beam.GlowStrength };
        var core = ShotColors.Hostile.Core with { A = (float)look.Beam.CoreStrength };
        AddGlow(batch, from, to, (float)look.Beam.GlowWidth / 2 * flicker, glow);
        var coreHalf = (float)look.Beam.CoreWidth / 2;
        GlowStroke.Add(batch, from, to, coreHalf, coreHalf, core, core);
        Vector2[] ends = [from, to];
        foreach (var end in ends)
        {
            SoftDisc.Add(batch, end, (float)look.EmitterRadius * 2.5f, glow);
            batch.AddDisc(end, (float)look.EmitterRadius, core);
        }
    }

    /// <summary>Soft light along the beam, brightest on its middle line and clear at its edges.</summary>
    private static void AddGlow(TriangleBatch batch, Vector2 from, Vector2 to, float half, Color color)
    {
        var side = (to - from).Normalized().Orthogonal() * half;
        var clear = color with { A = 0 };
        batch.AddQuad(from, to, to + side, from + side, color, color, clear, clear);
        batch.AddQuad(from, to, to - side, from - side, color, color, clear, clear);
    }
}

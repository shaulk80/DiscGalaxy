using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a hostile mortar's shells (decision 0046) in the red of the targets' shots (<see cref="ShotColors.Hostile"/>).
/// The marked spot is a ring as wide as the blast with a faint fill, and a second ring with a stronger fill that grows
/// from the middle and reaches the first at the burst, so the pilot reads where and when. The shell is a glowing ball that
/// swells at the top of its arc, so it reads as flying over the arena. Colors above 1 bloom with the 2D glow. Strengths,
/// widths and sizes are in game/data/art/mortar.json (<see cref="MortarLook"/>).
/// </summary>
public static class MortarArt
{
    private const int RingSegments = 64;

    /// <summary>The dark body's radius as a share of the shell's.</summary>
    private const float BodyShare = 0.6f;

    public static void DrawMark(CanvasItem canvas, MortarShell shell)
    {
        var look = ArtStore.Current.Mortar.Mark;
        var center = shell.Spot.ToGodot();
        var radius = (float)shell.Weapon.BlastRadius;
        var progress = (float)shell.Progress;
        var color = ShotColors.Hostile.Glow;
        var ringStrength = Mathf.Lerp((float)look.RingStrengthAtStart, (float)look.RingStrengthAtBurst, progress);
        var ringWidth = Mathf.Lerp((float)look.RingWidthAtStart, (float)look.RingWidthAtBurst, progress);
        canvas.DrawCircle(center, radius, color with { A = (float)look.Fill });
        canvas.DrawArc(center, radius, 0, Mathf.Tau, RingSegments, color with { A = ringStrength }, ringWidth, true);
        var growing = radius * progress;
        if (growing > 1)
        {
            var growingRing = ShotColors.Hostile.Core with { A = (float)look.GrowingRingStrength };
            canvas.DrawCircle(center, growing, color with { A = (float)look.GrowingFill });
            canvas.DrawArc(center, growing, 0, Mathf.Tau, RingSegments, growingRing, (float)look.GrowingRingWidth, true);
        }
    }

    public static void DrawShell(CanvasItem canvas, MortarShell shell)
    {
        var look = ArtStore.Current.Mortar.Shell;
        var progress = (float)shell.Progress;
        var center = shell.From.ToGodot().Lerp(shell.Spot.ToGodot(), progress);
        var size = (float)look.Radius * (1 + ((float)look.ArcGrowth * Mathf.Sin(Mathf.Pi * progress)));
        var batch = new TriangleBatch();
        SoftDisc.Add(batch, center, size * (float)look.GlowReach, ShotColors.Hostile.Glow with { A = (float)look.GlowStrength });
        batch.AddDisc(center, size, ShotColors.Hostile.Core);
        batch.AddDisc(center, size * BodyShare, look.Body.ToGodot());
        batch.Draw(canvas);
    }
}

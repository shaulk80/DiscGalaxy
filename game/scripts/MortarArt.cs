using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a hostile mortar's shells (decision 0046) in the red of the targets' shots (<see cref="ShotColors.Hostile"/>).
/// The marked spot is a ring as wide as the blast with a faint fill, and a second ring with a stronger fill that grows
/// from the middle and reaches the first at the burst, so the pilot reads where and when. The shell is a glowing ball that
/// swells at the top of its arc, so it reads as flying over the arena. Colors above 1 bloom with the 2D glow.
/// </summary>
public static class MortarArt
{
    private const int RingSegments = 64;

    /// <summary>Pixels from the shell's center to its rim on the ground.</summary>
    private const float ShellRadius = 6;

    /// <summary>How much larger the shell looks at the top of its arc, as a share of its size.</summary>
    private const float ArcGrowth = 1.2f;

    /// <summary>How strong the red is within the blast, where the growing ring has not come yet.</summary>
    private const float BlastFill = 0.05f;

    /// <summary>How strong the red is within the growing ring, on top of <see cref="BlastFill"/>.</summary>
    private const float GrowingFill = 0.3f;

    private static readonly Color Body = new(0.2f, 0.1f, 0.1f);

    public static void DrawMark(CanvasItem canvas, MortarShell shell)
    {
        var center = shell.Spot.ToGodot();
        var radius = (float)shell.Weapon.BlastRadius;
        var progress = (float)shell.Progress;
        var color = ShotColors.Hostile.Glow;
        canvas.DrawCircle(center, radius, color with { A = BlastFill });
        canvas.DrawArc(center, radius, 0, Mathf.Tau, RingSegments, color with { A = 0.55f + (0.45f * progress) }, 1.5f + progress, true);
        var growing = radius * progress;
        if (growing > 1)
        {
            canvas.DrawCircle(center, growing, color with { A = GrowingFill });
            canvas.DrawArc(center, growing, 0, Mathf.Tau, RingSegments, ShotColors.Hostile.Core with { A = 0.8f }, 2, true);
        }
    }

    public static void DrawShell(CanvasItem canvas, MortarShell shell)
    {
        var progress = (float)shell.Progress;
        var center = shell.From.ToGodot().Lerp(shell.Spot.ToGodot(), progress);
        var size = ShellRadius * (1 + (ArcGrowth * Mathf.Sin(Mathf.Pi * progress)));
        var batch = new TriangleBatch();
        SoftDisc.Add(batch, center, size * 2.4f, ShotColors.Hostile.Glow with { A = 0.5f });
        batch.AddDisc(center, size, ShotColors.Hostile.Core);
        batch.AddDisc(center, size * 0.6f, Body);
        batch.Draw(canvas);
    }
}

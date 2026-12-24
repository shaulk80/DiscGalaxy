using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a target's thrown branch (decision 0058) in the red of the targets' shots (<see cref="ShotColors.Hostile"/>): a
/// glowing rod with short twigs, spinning about its middle, with fading copies behind it, inside the faint circle it
/// sweeps, which is what hurts the ship. Colors above 1 bloom with the 2D glow. Strengths, widths and the spin are in
/// game/data/art/hostile-branch.json (<see cref="Core.HostileBranchLook"/>).
/// </summary>
public static class HostileBranchArt
{
    /// <summary>Fading copies behind the rod, and the angle from one to the next.</summary>
    private const int Trails = 3;

    private const float TrailStep = 0.24f;

    /// <summary>Where along each half of the rod its twigs grow, as shares of the radius, and how long and how far bent they are.</summary>
    private static readonly float[] TwigSpots = [0.32f, 0.62f];

    private const float TwigLength = 0.36f;

    private const float TwigBend = 0.75f;

    /// <summary>A twig's width at its foot as a share of the rod's, and the rod's at the rim.</summary>
    private const float TwigWidth = 0.8f;

    private const float TipWidth = 0.35f;

    private const int RimSegments = 48;

    /// <param name="radius">Pixels from its middle to the rim of the circle it sweeps.</param>
    /// <param name="strength">From 0, not there, to 1, in flight; between them as it spins up in its thrower's hands.</param>
    /// <param name="seconds">The arena's clock, for the spin; it stops in the tactical pause.</param>
    public static void Draw(CanvasItem canvas, Vector2 center, float radius, float strength, float seconds)
    {
        var look = ArtStore.Current.HostileBranch;
        var red = ShotColors.Hostile.Glow;
        canvas.DrawCircle(center, radius, red with { A = (float)look.Fill * strength });
        canvas.DrawArc(center, radius, 0, Mathf.Tau, RimSegments, red with { A = (float)look.RimStrength * strength }, (float)look.RimWidth, true);

        var angle = Mathf.PosMod(seconds * (float)look.TurnsPerSecond, 1) * Mathf.Tau;
        var core = (float)look.CoreWidth / 2;
        var batch = new TriangleBatch();
        for (var trail = Trails; trail > 0; trail--)
        {
            var fading = (float)look.TrailStrength * strength * (Trails + 1 - trail) / Trails;
            AddRod(batch, center, angle - (trail * TrailStep), radius, core, red with { A = fading });
        }

        AddRod(batch, center, angle, radius, (float)look.GlowWidth / 2, red with { A = (float)look.GlowStrength * strength });
        AddTwigs(batch, center, angle, radius, core, ShotColors.Hostile.Core with { A = strength });
        AddRod(batch, center, angle, radius, core, ShotColors.Hostile.Core with { A = strength });
        batch.Draw(canvas);
    }

    /// <summary>The rod: two halves that taper from the middle to the rim.</summary>
    private static void AddRod(TriangleBatch batch, Vector2 center, float angle, float radius, float halfWidth, Color color)
    {
        var half = Vector2.Right.Rotated(angle) * radius;
        GlowStroke.Add(batch, center, center + half, halfWidth, halfWidth * TipWidth, color, color);
        GlowStroke.Add(batch, center, center - half, halfWidth, halfWidth * TipWidth, color, color);
    }

    /// <summary>The twigs, on alternating sides, the same on both halves so the branch spins evenly.</summary>
    private static void AddTwigs(TriangleBatch batch, Vector2 center, float angle, float radius, float halfWidth, Color color)
    {
        for (var half = 0; half < 2; half++)
        {
            var along = angle + (Mathf.Pi * half);
            for (var twig = 0; twig < TwigSpots.Length; twig++)
            {
                var side = twig % 2 == 0 ? 1 : -1;
                var foot = center + (Vector2.Right.Rotated(along) * radius * TwigSpots[twig]);
                var tip = foot + (Vector2.Right.Rotated(along + (side * TwigBend)) * radius * TwigLength);
                GlowStroke.Add(batch, foot, tip, halfWidth * TwigWidth, 0, color, color);
            }
        }
    }
}

using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the link through which a mender repairs another enemy (decision 0048): a glowing line between the two hulls with
/// beads that run from the mender to its patient, and a bright source on the mender's hull, so the pilot sees which of
/// them to hit to cut it, also when the two fly close together.
/// </summary>
public static class MendArt
{
    /// <summary>Pixels between two beads.</summary>
    private const float BeadGap = 48;

    /// <summary>Pixels a second the beads run.</summary>
    private const float BeadSpeed = 190;

    private const float BeadRadius = 4;

    /// <summary>Pixels of the ring around the source on the mender's hull, and of its glow.</summary>
    private const float SourceRadius = 11;

    private const float SourceGlow = 20;

    private const float GlowHalfWidth = 6;

    private const float CoreHalfWidth = 1.3f;

    /// <param name="color">The color of repairs, as the ring of an enemy that is repaired.</param>
    /// <param name="seconds">The arena's clock, which moves the beads; it stops in the tactical pause.</param>
    public static void Draw(CanvasItem canvas, Vector2 mender, Vector2 patient, Color color, float seconds)
    {
        var batch = new TriangleBatch();
        var glow = color with { A = 0.22f };
        var core = color with { A = 0.85f };
        GlowStroke.Add(batch, mender, patient, GlowHalfWidth, GlowHalfWidth, glow, glow);
        GlowStroke.Add(batch, mender, patient, CoreHalfWidth, CoreHalfWidth, core, core);
        var length = mender.DistanceTo(patient);
        for (var along = Mathf.PosMod(seconds * BeadSpeed, BeadGap); along < length; along += BeadGap)
        {
            var bead = mender.MoveToward(patient, along);
            SoftDisc.Add(batch, bead, BeadRadius * 2.5f, color with { A = 0.6f });
            batch.AddDisc(bead, BeadRadius, Colors.White);
        }

        SoftDisc.Add(batch, mender, SourceGlow, color with { A = 0.7f });
        batch.AddDisc(mender, BeadRadius * 1.5f, Colors.White);
        batch.Draw(canvas);
        canvas.DrawArc(mender, SourceRadius, 0, Mathf.Tau, 24, Colors.White, 2, true);
    }
}

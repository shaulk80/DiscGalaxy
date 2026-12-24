using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the link through which a mender repairs another enemy (decision 0048): a glowing line between the two hulls with
/// beads that run from the mender to its patient, and a bright source on the mender's hull, so the pilot sees which of
/// them to hit to cut it, also when the two fly close together. Its color is that of repairs
/// (<see cref="ArtLooks.Repair"/>); strengths, widths and sizes are in game/data/art/mend-link.json
/// (<see cref="MendLinkLook"/>).
/// </summary>
public static class MendArt
{
    private const int RingSegments = 24;

    /// <param name="seconds">The arena's clock, which moves the beads; it stops in the tactical pause.</param>
    public static void Draw(CanvasItem canvas, Vector2 mender, Vector2 patient, float seconds)
    {
        var look = ArtStore.Current.MendLink;
        var color = ArtStore.Current.Repair;
        var batch = new TriangleBatch();
        AddLine(batch, look.Line, mender, patient, color);
        AddBeads(batch, look.Beads, mender, patient, color, seconds);
        SoftDisc.Add(batch, mender, (float)look.Source.GlowRadius, color with { A = (float)look.Source.GlowStrength });
        batch.AddDisc(mender, (float)look.Source.Radius, Colors.White);
        batch.Draw(canvas);
        canvas.DrawArc(mender, (float)look.Source.RingRadius, 0, Mathf.Tau, RingSegments, Colors.White, (float)look.Source.RingWidth, true);
    }

    private static void AddLine(TriangleBatch batch, GlowLineLook look, Vector2 mender, Vector2 patient, Color color)
    {
        var glow = color with { A = (float)look.GlowStrength };
        var core = color with { A = (float)look.CoreStrength };
        var glowHalf = (float)look.GlowWidth / 2;
        var coreHalf = (float)look.CoreWidth / 2;
        GlowStroke.Add(batch, mender, patient, glowHalf, glowHalf, glow, glow);
        GlowStroke.Add(batch, mender, patient, coreHalf, coreHalf, core, core);
    }

    private static void AddBeads(TriangleBatch batch, MendBeadsLook look, Vector2 mender, Vector2 patient, Color color, float seconds)
    {
        var gap = (float)look.Gap;
        var radius = (float)look.Radius;
        var glow = color with { A = (float)look.GlowStrength };
        var length = mender.DistanceTo(patient);
        for (var along = Mathf.PosMod(seconds * (float)look.Speed, gap); along < length; along += gap)
        {
            var bead = mender.MoveToward(patient, along);
            SoftDisc.Add(batch, bead, radius * (float)look.GlowReach, glow);
            batch.AddDisc(bead, radius, Colors.White);
        }
    }
}

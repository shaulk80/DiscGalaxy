using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a target's mine (decision 0056) in the red of the targets' shots (<see cref="ShotColors.Hostile"/>): a dark body
/// with four long spikes, unlike the studded disc of the ship's own (<see cref="MineArt"/>), and a light in the middle.
/// Its trigger ring always shows, since the pilot must keep out of it: faint while the mine arms and an arc closes
/// around the body, stronger and faintly filled once it is armed, and flashing with each blink of the light. Colors
/// above 1 bloom with the 2D glow. Strengths, widths and sizes are in game/data/art/hostile-mine.json
/// (<see cref="Core.HostileMineLook"/>).
/// </summary>
public static class HostileMineArt
{
    private const int Spikes = 4;

    /// <summary>Half a spike's width at its foot and its tip, as shares of the body's radius.</summary>
    private const float SpikeFoot = 0.28f;

    private const float SpikeTip = 0.08f;

    /// <summary>The dark body's radius as a share of the rim's.</summary>
    private const float BodyShare = 0.84f;

    private const float LightShare = 0.32f;

    /// <summary>The arming arc's radius as a multiple of the body's.</summary>
    private const float ArcShare = 1.45f;

    /// <summary>The light while the mine arms and between two blinks, as a share of its full color.</summary>
    private const float DimLight = 0.35f;

    private const int RingSegments = 64;

    public static void Draw(CanvasItem canvas, MineLook mine)
    {
        var look = ArtStore.Current.HostileMine;
        var center = mine.Position;
        var radius = (float)look.Radius;
        var red = ShotColors.Hostile.Glow;
        if (mine.IsArmed)
        {
            canvas.DrawCircle(center, mine.TriggerRadius, red with { A = (float)look.Fill });
        }

        var armed = Mathf.Lerp((float)look.RingStrengthArmed, (float)look.RingStrengthBlink, mine.Blink);
        var ring = red with { A = mine.IsArmed ? armed : (float)look.RingStrengthArming };
        canvas.DrawArc(center, mine.TriggerRadius, 0, Mathf.Tau, RingSegments, ring, (float)look.RingWidth, true);

        var batch = new TriangleBatch();
        if (mine.Blink > 0)
        {
            SoftDisc.Add(batch, center, radius * (float)look.GlowReach, red with { A = (float)look.GlowStrength * mine.Blink });
        }

        for (var spike = 0; spike < Spikes; spike++)
        {
            var direction = Vector2.Right.Rotated((Mathf.Tau * spike / Spikes) + (Mathf.Pi / 4));
            GlowStroke.Add(batch, center + (direction * radius * BodyShare), center + (direction * (radius + (float)look.SpikeLength)), radius * SpikeFoot, radius * SpikeTip, red, red);
        }

        var light = ShotColors.Hostile.Core;
        batch.AddDisc(center, radius, red);
        batch.AddDisc(center, radius * BodyShare, look.Body.ToGodot());
        batch.AddDisc(center, radius * LightShare, ((light * DimLight) with { A = 1 }).Lerp(light, mine.Blink));
        batch.Draw(canvas);
        if (!mine.IsArmed)
        {
            var start = -Mathf.Pi / 2;
            canvas.DrawArc(center, radius * ArcShare, start, start + (Mathf.Tau * mine.Arming), 24, red, (float)look.RingWidth, true);
        }
    }
}

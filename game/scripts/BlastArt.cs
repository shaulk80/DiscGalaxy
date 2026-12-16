using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a blast missile's explosion (the mark's size is the blast radius): a white-hot flash, then a fireball with
/// embers that turns to smoke, like a kill's but sized to the blast (<see cref="ExplosionArt.AddFire"/>), under a
/// soft, uneven front of heat that races out to the blast radius, slows there and fades, so the reach shows without
/// a hard ring (owner's hand test, 2026-12-09). Colors above 1 bloom with the 2D glow. All of it is one draw call
/// (<see cref="TriangleBatch"/>).
/// </summary>
public static class BlastArt
{
    /// <summary>Seconds a blast takes to run out and clear.</summary>
    public const double Seconds = 0.7;

    /// <summary>The flash lasts this share of the blast.</summary>
    private const float FlashUntil = 0.12f;

    /// <summary>The fireball's size as a share of the blast radius.</summary>
    private const float FireShare = 0.4f;

    /// <summary>How far the front strays in and out, as a share of its radius.</summary>
    private const float Wobble = 0.07f;

    private static readonly Color Flash = new(3f, 2.6f, 2.6f);

    /// <summary>The front: pale heat with a hint of the missile's magenta, faint so it never reads as a ring.</summary>
    private static readonly Color Heat = new(1.1f, 0.8f, 0.95f);

    public static void Draw(CanvasItem canvas, FadingMark blast)
    {
        var progress = Mathf.Clamp(blast.Progress, 0, 1);
        var fade = 1 - progress;
        var center = blast.Position;
        var size = blast.Size;
        var seed = SeedNoise.At(center);
        var front = size * (0.2f + (0.8f * (1 - (fade * fade * fade))));
        var strength = 0.3f * fade * fade;
        var clear = Heat with { A = 0 };
        var behind = new RingArc(center, front * 0.7f, front, 0, Mathf.Tau, Wobble, seed);
        var ahead = behind with { Inner = front, Outer = front + (size * 0.08f) };
        var batch = new TriangleBatch();
        RingBand.Add(batch, behind, clear, Heat with { A = strength });
        RingBand.Add(batch, ahead, Heat with { A = strength }, clear);
        ExplosionArt.AddFire(batch, center, size * FireShare, progress, seed);
        if (progress < FlashUntil)
        {
            var flash = 1 - (progress / FlashUntil);
            SoftDisc.Add(batch, center, size * 0.45f, Flash with { A = flash * flash });
        }

        batch.Draw(canvas);
    }
}

using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a muzzle flash: a white-hot core, a tongue of fire forward along the shot whose length flickers, two
/// short side spikes and a colored halo, all shrinking and fading over the flash's few frames.
/// </summary>
public static class MuzzleFlashArt
{
    /// <summary>Angle of the side spikes from the shot's direction, in radians.</summary>
    private const float SpikeAngle = 1.2f;

    private const ulong FlickerSalt = 0x51A5;

    public static void Draw(CanvasItem canvas, Vector2 muzzle, MuzzleFlash flash)
    {
        var fade = 1 - flash.Progress;
        if (fade <= 0)
        {
            return;
        }

        var size = flash.Size * (0.6f + (0.4f * fade));
        var colors = flash.Colors;
        var forward = flash.Direction;
        var reach = size * (1.1f + (0.5f * GlowStroke.Flicker(FlickerSalt)));
        var back = muzzle - (forward * size * 0.1f);
        var tip = muzzle + (forward * reach);
        canvas.DrawCircle(muzzle, size * 0.5f, colors.Glow with { A = 0.12f * fade });
        canvas.DrawCircle(muzzle, size * 0.3f, colors.Glow with { A = 0.3f * fade });
        GlowStroke.Draw(canvas, back, tip, size * 0.3f, 0, colors.Glow with { A = fade }, colors.Glow with { A = 0 });
        GlowStroke.Draw(canvas, back, muzzle + (forward * reach * 0.7f), size * 0.13f, 0, colors.Core with { A = fade }, colors.Core with { A = 0 });
        foreach (var turn in (float[])[SpikeAngle, -SpikeAngle])
        {
            var spike = muzzle + (forward.Rotated(turn) * size * 0.5f);
            GlowStroke.Draw(canvas, muzzle, spike, size * 0.07f, 0, colors.Core with { A = fade }, colors.Glow with { A = 0 });
        }

        canvas.DrawCircle(muzzle, size * 0.16f * fade, colors.Core);
    }
}

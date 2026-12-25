using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a teleport (decision 0060): the marked spot, a ring as wide as the enemy that grows stronger, with a second ring that
/// closes in on it and meets it as the enemy lands, so the pilot reads where and when; and a flash that spreads from where
/// the enemy left and where it landed. Strengths, widths, reaches and the color are in game/data/art/teleport.json
/// (<see cref="TeleportLook"/>).
/// </summary>
public static class TeleportArt
{
    private const int RingSegments = 64;

    public static void DrawMark(CanvasItem canvas, TeleportMark mark)
    {
        var look = ArtStore.Current.Teleport;
        var color = look.Color.ToGodot();
        var center = mark.Shape.Center.ToGodot();
        var radius = (float)mark.Shape.Radius;
        var progress = (float)mark.Progress;
        var strength = Mathf.Lerp((float)look.RingStrengthAtStart, (float)look.RingStrengthAtLanding, progress);
        var closing = radius * Mathf.Lerp((float)look.ClosingReach, 1, progress);
        canvas.DrawCircle(center, radius, color with { A = (float)look.Fill });
        canvas.DrawArc(center, radius, 0, Mathf.Tau, RingSegments, color with { A = strength }, (float)look.RingWidth, true);
        canvas.DrawArc(center, closing, 0, Mathf.Tau, RingSegments, color with { A = (float)look.ClosingStrength }, (float)look.ClosingWidth, true);
    }

    /// <param name="flash">Its size is the enemy's radius.</param>
    public static void DrawFlash(CanvasItem canvas, FadingMark flash)
    {
        var look = ArtStore.Current.Teleport;
        var color = look.Color.ToGodot();
        var progress = Mathf.Clamp(flash.Progress, 0, 1);
        var fade = 1 - progress;
        var reach = flash.Size * Mathf.Lerp(1, (float)look.FlashReach, 1 - (fade * fade));
        var strength = (float)look.FlashStrength * fade;
        SoftDisc.Draw(canvas, flash.Position, reach, color with { A = strength * fade });
        canvas.DrawArc(flash.Position, reach, 0, Mathf.Tau, RingSegments, color with { A = strength }, (float)look.RingWidth, true);
    }
}

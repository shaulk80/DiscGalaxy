using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the siege cannon's shell in flight (decision 0040): a heavy dark ball with a light in the missile's magenta
/// (<see cref="ShotColors.Missile"/>, the player's explosives) and a short glowing tail, inside a thin ring as wide as
/// its blast, so the pilot sees what a detonation would reach. Until the shell is armed its light and ring are dim.
/// Colors above 1 bloom with the 2D glow.
/// </summary>
public static class ShellArt
{
    /// <summary>Pixels from the shell's center to its rim.</summary>
    private const float Radius = 8;

    private const float LightRadius = 4;

    /// <summary>Seconds of flight the tail shows: at 550 px/s, 44 px.</summary>
    private const float TailSeconds = 0.08f;

    private const int RingSegments = 64;

    private const float RingWidth = 1.5f;

    private static readonly Color Body = new(0.16f, 0.15f, 0.2f);

    private static readonly Color Rim = new(0.75f, 0.7f, 0.85f);

    /// <summary>The light before the shell is armed.</summary>
    private static readonly Color Dim = new(0.55f, 0.3f, 0.45f);

    private static readonly Color Lit = new(2.6f, 0.8f, 2.2f);

    private static readonly Color Tail = new(1f, 0.4f, 0.85f);

    private static readonly Color DimRing = new(1f, 0.4f, 0.85f, 0.12f);

    private static readonly Color LitRing = new(1f, 0.4f, 0.85f, 0.45f);

    public static void Draw(CanvasItem canvas, Shell shell)
    {
        var center = shell.Position.ToGodot();
        var tail = center - (shell.Velocity.ToGodot() * TailSeconds);
        var batch = new TriangleBatch();
        GlowStroke.Add(batch, tail, center, 0, Radius, Tail with { A = 0 }, Tail with { A = 0.6f });
        SoftDisc.Add(batch, center, Radius * 2.2f, Tail with { A = shell.IsArmed ? 0.45f : 0.15f });
        batch.AddDisc(center, Radius, Rim);
        batch.AddDisc(center, Radius - 1.5f, Body);
        batch.AddDisc(center, LightRadius, shell.IsArmed ? Lit : Dim);
        batch.Draw(canvas);
        canvas.DrawArc(center, (float)shell.Weapon.BlastRadius, 0, Mathf.Tau, RingSegments, shell.IsArmed ? LitRing : DimRing, RingWidth, true);
    }
}

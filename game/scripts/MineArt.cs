using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws one of the ship's mines (decision 0038) in code, in the M5 style: a small dark disc with six studs around its
/// rim and a light in the middle. While it arms, the light glows dim and a thin magenta arc closes around the disc;
/// once armed, the light blinks in the missile's magenta (<see cref="ShotColors.Missile"/>, the player's explosives),
/// faster in its last seconds, and each blink lights a faint ring at the trigger radius, so the player reads how
/// near a target must come. Colors above 1 bloom with the 2D glow. All of it is one draw call
/// (<see cref="TriangleBatch"/>) but for the arcs.
/// </summary>
public static class MineArt
{
    /// <summary>Pixels from the mine's center to its rim.</summary>
    public const float Radius = 9;

    private const int Studs = 6;

    /// <summary>Pixels the studs stand out past the rim.</summary>
    private const float StudLength = 3.5f;

    private const float LightRadius = 2.4f;

    /// <summary>Pixels from the rim to the arming arc.</summary>
    private const float ArcGap = 4;

    private static readonly Color Body = new(0.16f, 0.15f, 0.2f);

    private static readonly Color Rim = new(0.55f, 0.52f, 0.62f);

    private static readonly Color Stud = new(0.7f, 0.68f, 0.78f);

    /// <summary>The light while the mine arms: a dim warm glow, not yet a warning.</summary>
    private static readonly Color Dim = new(0.55f, 0.3f, 0.45f);

    /// <summary>The armed light at the height of a blink: the missile's magenta, bright enough to bloom.</summary>
    private static readonly Color Lit = new(2.6f, 0.8f, 2.2f);

    private static readonly Color Arc = new(1f, 0.4f, 0.85f, 0.6f);

    public static void Draw(CanvasItem canvas, MineLook mine)
    {
        var center = mine.Position;
        var batch = new TriangleBatch();
        if (mine.Blink > 0)
        {
            SoftDisc.Add(batch, center, Radius * 2.2f, Lit with { A = 0.35f * mine.Blink });
        }

        for (var stud = 0; stud < Studs; stud++)
        {
            var direction = Vector2.Right.Rotated(Mathf.Tau * stud / Studs);
            GlowStroke.Add(batch, center + (direction * (Radius - 1)), center + (direction * (Radius + StudLength)), 1.1f, 0.8f, Stud, Stud);
        }

        batch.AddDisc(center, Radius, Rim);
        batch.AddDisc(center, Radius - 1.2f, Body);
        batch.AddDisc(center, LightRadius, mine.IsArmed ? Dim.Lerp(Lit, mine.Blink) : Dim);
        batch.Draw(canvas);
        if (!mine.IsArmed)
        {
            var start = -Mathf.Pi / 2;
            canvas.DrawArc(center, Radius + ArcGap, start, start + (Mathf.Tau * mine.Arming), 24, Arc, 1.2f, true);
        }
        else if (mine.Blink > 0)
        {
            canvas.DrawArc(center, mine.TriggerRadius, 0, Mathf.Tau, 48, Arc with { A = 0.3f * mine.Blink }, 1.2f, true);
        }
    }
}

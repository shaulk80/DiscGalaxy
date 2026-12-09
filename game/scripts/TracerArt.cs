using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a round in flight as a glowing tracer: a white-hot head with a colored halo, and a streak behind it along
/// its velocity that tapers and fades, longer for a faster round, so its path reads at a glance. The head's core is
/// brighter than white, so it blooms. A heavier round (<see cref="ShotWeight"/>) is thicker and longer.
/// </summary>
public static class TracerArt
{
    /// <summary>Seconds of flight the streak shows: at 1100 px/s, 35 px.</summary>
    private const float StreakSeconds = 0.032f;

    private const float ShortestStreak = 16;

    private const float LongestStreak = 44;

    /// <summary>Half widths at weight 1, in pixels.</summary>
    private const float GlowHalfWidth = 3f;

    private const float CoreHalfWidth = 1.2f;

    private const float HaloRadius = 3.6f;

    private const float HeadRadius = 1.4f;

    public static void Draw(CanvasItem canvas, Vector2 position, Vector2 velocity, float weight, ShotColors colors)
    {
        var speed = velocity.Length();
        var forward = speed > 0 ? velocity / speed : Vector2.Right;
        var length = Mathf.Clamp(speed * StreakSeconds, ShortestStreak, LongestStreak) * (0.85f + (0.15f * weight));
        var tail = position - (forward * length);
        GlowStroke.Draw(canvas, tail, position, 0, GlowHalfWidth * weight, colors.Glow with { A = 0 }, colors.Glow with { A = 0.55f });
        GlowStroke.Draw(canvas, tail, position, 0, CoreHalfWidth * weight, colors.Core with { A = 0 }, colors.Core);
        canvas.DrawCircle(position, HaloRadius * weight, colors.Glow with { A = 0.12f });
        canvas.DrawCircle(position, HaloRadius * weight * 0.6f, colors.Glow with { A = 0.3f });
        canvas.DrawCircle(position, HeadRadius * weight, colors.Core);
    }
}

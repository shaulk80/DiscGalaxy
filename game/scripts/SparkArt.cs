using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a hit on a hull, an asteroid or the wall (<see cref="SparkBurst"/>): a white-hot pop where it struck and
/// sparks thrown off the surface, around its normal, that streak out, slow, cool from white to orange and die; a
/// heavier hit throws more of them, farther. Colors above 1 bloom with the 2D glow.
/// </summary>
public static class SparkArt
{
    /// <summary>Seconds a spray of sparks lasts.</summary>
    public const double Seconds = 0.3;

    /// <summary>Pixels the sparks fly at weight 1 (<see cref="ShotWeight"/>).</summary>
    public const float Reach = 30;

    /// <summary>How widely the sparks spread around the normal, in radians.</summary>
    private const float Spread = 2.2f;

    private const int FewestSparks = 3;

    private const int MostSparks = 9;

    /// <summary>Pixels of reach per spark.</summary>
    private const float ReachPerSpark = 5;

    private static readonly Color Pop = new(3f, 2.6f, 2f);

    private static readonly Color Hot = new(2.6f, 2.1f, 1.2f);

    private static readonly Color Cool = new(1.6f, 0.55f, 0.12f);

    public static void Draw(CanvasItem canvas, SparkBurst burst)
    {
        var mark = burst.Mark;
        var progress = Mathf.Clamp(mark.Progress, 0, 1);
        var fade = 1 - progress;
        var flown = 1 - (fade * fade);
        var all = burst.Normal.IsZeroApprox();
        var count = Mathf.Clamp(Mathf.RoundToInt(mark.Size / ReachPerSpark), FewestSparks, MostSparks);
        var color = Hot.Lerp(Cool, progress);
        for (var spark = 0; spark < count; spark++)
        {
            var turn = all ? Mathf.Tau * SeedNoise.Unit(burst.Seed, spark * 2) : (SeedNoise.Unit(burst.Seed, spark * 2) - 0.5f) * Spread;
            var direction = (all ? Vector2.Right : burst.Normal).Rotated(turn);
            var reach = mark.Size * (0.5f + (0.5f * SeedNoise.Unit(burst.Seed, (spark * 2) + 1)));
            var tip = mark.Position + (direction * reach * flown);
            var tail = tip - (direction * reach * (0.2f + (0.4f * fade)));
            GlowStroke.Draw(canvas, tail, tip, 0, 1.8f, color with { A = 0 }, color with { A = fade });
        }

        SoftDisc.Draw(canvas, mark.Position, mark.Size * 0.25f * fade * fade, Pop with { A = fade });
    }
}

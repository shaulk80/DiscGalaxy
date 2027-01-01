using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws a pulse of the star's heat on a hull (decision 0073): flames licked off it, away from the star, that cool and die behind
/// it. Unlike the sparks of a hit they come off the whole side that faces the star. The color is in game/data/art/star.json.
/// </summary>
public static class BurnArt
{
    /// <summary>Seconds the flames of a pulse last, longer than the time between two, so a hull in the heat burns without a gap.</summary>
    public const double Seconds = 0.5;

    private const int Flames = 12;

    /// <summary>How far a flame flies, as a share of the hull's size.</summary>
    private const float Flight = 1.3f;

    /// <summary>Half the width of a flame at its root, as a share of the hull's size.</summary>
    private const float HeadWidth = 0.07f;

    /// <param name="burst">Its mark lies on the hull's middle and is as large as the hull; its normal points away from the star.</param>
    public static void Draw(CanvasItem canvas, SparkBurst burst)
    {
        var mark = burst.Mark;
        var fade = 1 - Mathf.Clamp(mark.Progress, 0, 1);
        var hot = ArtStore.Current.Star.Flame.ToGodot();
        var cool = ArtStore.Current.Star.Heat.ToGodot();
        var side = burst.Normal.Orthogonal();
        var batch = new TriangleBatch();
        for (var flame = 0; flame < Flames; flame++)
        {
            var across = ((flame + SeedNoise.Unit(burst.Seed, flame * 2)) / Flames * 2) - 1;
            var start = (side * across * 0.85f) - (burst.Normal * 0.6f * Mathf.Sqrt(1 - (across * across)));
            var pace = Flight * (0.5f + (0.5f * SeedNoise.Unit(burst.Seed, (flame * 2) + 1)));
            var head = mark.Position + ((start + (burst.Normal * pace * (1 - (fade * fade)))) * mark.Size);
            var tip = head + (burst.Normal * mark.Size * 1.1f * fade);
            var color = cool.Lerp(hot, fade);
            var width = mark.Size * HeadWidth * fade;
            SoftDisc.Add(batch, head, width * 4, cool with { A = 0.3f * fade });
            SoftDisc.Add(batch, head, width * 1.5f, color with { A = 0.8f * fade });
            GlowStroke.Add(batch, head, tip, width, 0, color with { A = 0.8f * fade }, cool with { A = 0 });
        }

        batch.Draw(canvas);
    }
}

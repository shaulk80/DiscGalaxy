using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Draws the dust a hull throws up as it hits the planet (decision 0073): puffs that roll away along the ground to both sides and
/// up, grow and thin out. The color is the surface's own, in game/data/art/planet.json.
/// </summary>
public static class DustPuffArt
{
    public const double Seconds = 0.9;

    /// <summary>Pixels the dust rolls at weight 1 (<see cref="ShotWeight"/>).</summary>
    public const float Reach = 45;

    private const int Puffs = 12;

    private const float Strength = 0.5f;

    /// <param name="burst">Its mark lies where the hull met the ground; its normal points up from there.</param>
    public static void Draw(CanvasItem canvas, SparkBurst burst, Color dust)
    {
        var mark = burst.Mark;
        var fade = 1 - Mathf.Clamp(mark.Progress, 0, 1);
        var flown = 1 - (fade * fade);
        var color = dust with { A = Strength * fade };
        var along = burst.Normal.Orthogonal();
        var batch = new TriangleBatch();
        for (var puff = 0; puff < Puffs; puff++)
        {
            var across = ((puff + SeedNoise.Unit(burst.Seed, puff * 2)) / Puffs * 2) - 1;
            var rise = 0.15f + (0.5f * SeedNoise.Unit(burst.Seed, (puff * 2) + 1) * (1 - Mathf.Abs(across)));
            var spot = mark.Position + (((along * across) + (burst.Normal * rise)) * mark.Size * flown);
            SoftDisc.Add(batch, spot, mark.Size * (0.12f + (0.22f * flown)), color);
        }

        batch.Draw(canvas);
    }
}

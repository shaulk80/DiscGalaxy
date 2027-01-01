using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>What the arena itself does to hulls, as it looks for a moment (decision 0073): the flames of the star's heat (<see cref="BurnArt"/>) and the dust of an impact on the planet (<see cref="DustPuffArt"/>).</summary>
public sealed class ArenaHits
{
    private List<SparkBurst> _burns = [];

    private List<SparkBurst> _dust = [];

    public IReadOnlyList<SparkBurst> Burns => _burns;

    public IReadOnlyList<SparkBurst> Dust => _dust;

    public bool IsEmpty => _burns.Count == 0 && _dust.Count == 0;

    /// <param name="center">The hull's middle.</param>
    /// <param name="size">Pixels from there to its farthest corner.</param>
    /// <param name="awayFromStar">Unit vector.</param>
    public void AddBurn(Vector2 center, float size, Vector2 awayFromStar)
    {
        _burns.Add(new SparkBurst(new FadingMark(center, size, 0, BurnArt.Seconds), awayFromStar, SeedNoise.At(center)));
    }

    /// <param name="spot">Where the hull met the ground.</param>
    /// <param name="up">Unit vector away from the planet.</param>
    public void AddImpact(Vector2 spot, Vector2 up, double damage)
    {
        _dust.Add(new SparkBurst(new FadingMark(spot, DustPuffArt.Reach * ShotWeight.Of(damage), 0, DustPuffArt.Seconds), up, SeedNoise.At(spot)));
    }

    public void Advance(double delta)
    {
        _burns = Older(_burns, delta);
        _dust = Older(_dust, delta);
    }

    private static List<SparkBurst> Older(List<SparkBurst> bursts, double delta)
    {
        return [.. bursts.Select(burst => burst with { Mark = burst.Mark with { Age = burst.Mark.Age + delta } }).Where(burst => burst.Mark.Progress < 1)];
    }
}

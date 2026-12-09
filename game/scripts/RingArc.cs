using Godot;

namespace DiscGalaxy.Game;

/// <summary>A band between two circles around a center, from one angle to another, for <see cref="RingBand"/>.</summary>
/// <param name="Inner">Pixels from the center to the band's inner edge.</param>
/// <param name="Outer">Pixels from the center to the band's outer edge.</param>
/// <param name="From">Radians where the band starts.</param>
/// <param name="To">Radians where it ends, past <paramref name="From"/>.</param>
/// <param name="Wobble">How far the band strays in and out around the ring, as a share of its radius; 0 for a true circle.</param>
/// <param name="Seed">Picks the band's wobble (<see cref="SeedNoise"/>).</param>
public readonly record struct RingArc(Vector2 Center, float Inner, float Outer, float From, float To, float Wobble = 0, ulong Seed = 0)
{
    /// <summary>The band all the way round.</summary>
    public static RingArc Full(Vector2 center, float inner, float outer)
    {
        return new RingArc(center, inner, outer, 0, Mathf.Tau);
    }

    /// <summary>What the radii are multiplied by at the angle: a few slow waves around the ring, fixed by the seed.</summary>
    public float Scale(float angle)
    {
        if (Wobble == 0)
        {
            return 1;
        }

        var waves = (0.5f * Mathf.Sin((3 * angle) + Phase(0))) + (0.3f * Mathf.Sin((5 * angle) + Phase(1))) + (0.2f * Mathf.Sin((8 * angle) + Phase(2)));
        return 1 + (Wobble * waves);
    }

    private float Phase(int wave)
    {
        return Mathf.Tau * SeedNoise.Unit(Seed, wave);
    }
}

using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: a small seamless nebula texture made from noise once, at first use, to be drawn stretched and tiled
/// behind the stars (<see cref="StarBackdrop"/>). Low resolution is enough: a nebula has no sharp edges.
/// </summary>
public static class NebulaTexture
{
    private const int Size = 256;

    private const int Seed = 7;

    /// <summary>Below this density the sky stays clear; from the upper one on, the nebula is at its thickest.</summary>
    private const float ClearBelow = 0.45f;

    private const float ThickFrom = 0.85f;

    private const float MaxAlpha = 0.5f;

    private static readonly Color Blue = new(0.12f, 0.2f, 0.55f);

    private static readonly Color Violet = new(0.5f, 0.15f, 0.45f);

    private static Texture2D? _texture;

    public static Texture2D Texture => _texture ??= Create();

    private static ImageTexture Create()
    {
        var density = SeamlessNoise(Seed, 0.012f);
        var tint = SeamlessNoise(Seed + 1, 0.006f);
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var alpha = Mathf.SmoothStep(ClearBelow, ThickFrom, density.GetPixel(x, y).R) * MaxAlpha;
                image.SetPixel(x, y, Blue.Lerp(Violet, tint.GetPixel(x, y).R) with { A = alpha });
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    private static Image SeamlessNoise(int seed, float frequency)
    {
        var noise = new FastNoiseLite { Seed = seed, Frequency = frequency, FractalOctaves = 4 };
        return noise.GetSeamlessImage(Size, Size);
    }
}

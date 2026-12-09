using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Fixed randomness for the effects: a seed from where something happened, so each break-up, burst and spray has
/// its own look, and numbers from that seed that stay the same on every frame, so the pieces keep their paths.
/// </summary>
public static class SeedNoise
{
    /// <summary>A seed from a place in the arena, rounded to whole pixels.</summary>
    public static ulong At(Vector2 position)
    {
        return SplitMix.Mix(((ulong)Mathf.RoundToInt(position.X) << 32) ^ (uint)Mathf.RoundToInt(position.Y));
    }

    /// <summary>A number from 0 to 1 for the seed and the salt; another salt gives an unrelated one.</summary>
    public static float Unit(ulong seed, int salt)
    {
        var mixed = SplitMix.Mix(seed ^ ((ulong)salt * 0x9E3779B97F4A7C15UL));
        return (mixed >> 40) / (float)(1UL << 24);
    }
}

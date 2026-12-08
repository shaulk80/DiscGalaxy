namespace DiscGalaxy.Core;

/// <summary>
/// SplitMix64: a small, fast generator of repeatable numbers from a seed, for layouts that must come out the same
/// every time without being stored (<see cref="DustField"/>, <see cref="ScorchLayout"/>).
/// </summary>
public static class SplitMix
{
    /// <summary>A number from 0 (inclusive) to 1 (exclusive); advances the state.</summary>
    public static double NextUnit(ref ulong state)
    {
        state += 0x9E3779B97F4A7C15UL;
        return (Mix(state) >> 11) * (1.0 / (1UL << 53));
    }

    /// <summary>Scrambles the bits of a value, so nearby inputs give unrelated outputs.</summary>
    public static ulong Mix(ulong value)
    {
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}

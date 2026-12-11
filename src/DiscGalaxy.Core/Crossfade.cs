namespace DiscGalaxy.Core;

/// <summary>
/// The equal-power crossfade between two music tracks: while one fades in and the other out, the sum of their powers
/// stays the same, so the music does not dip in the middle of the change.
/// </summary>
public static class Crossfade
{
    /// <summary>The amplitude share of the track that fades in.</summary>
    /// <param name="progress">From 0 (start of the fade) to 1 (its end); values outside are taken as the nearest end.</param>
    public static double FadeIn(double progress)
    {
        return Math.Sin(Math.Clamp(progress, 0, 1) * Math.PI / 2);
    }

    /// <summary>The amplitude share of the track that fades out.</summary>
    /// <param name="progress">From 0 (start of the fade) to 1 (its end); values outside are taken as the nearest end.</param>
    public static double FadeOut(double progress)
    {
        return Math.Cos(Math.Clamp(progress, 0, 1) * Math.PI / 2);
    }

    /// <summary>An amplitude share as decibels, down to <see cref="VolumeCurve.SilentDb"/> for silence.</summary>
    public static double Decibels(double share)
    {
        return share <= 0 ? VolumeCurve.SilentDb : Math.Max(VolumeCurve.SilentDb, 20 * Math.Log10(share));
    }
}

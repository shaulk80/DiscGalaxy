namespace DiscGalaxy.Core;

/// <summary>
/// Turns a volume slider's percent into decibels for its audio bus. The slider sets the loudness the ear hears, so
/// the amplitude is the share squared: 50 % is -12 dB (a little more than half as loud), 10 % is -40 dB, 0 % silence.
/// </summary>
public static class VolumeCurve
{
    /// <summary>The quietest level, as Godot's own bus volume goes; 1 % already reaches it.</summary>
    public const double SilentDb = -80;

    /// <param name="percent">From 0 to 100; values outside are taken as the nearest end.</param>
    public static double Decibels(int percent)
    {
        var share = Math.Clamp(percent, PlayerSettings.MinVolume, PlayerSettings.MaxVolume) / (double)PlayerSettings.MaxVolume;
        if (share <= 0)
        {
            return SilentDb;
        }

        return Math.Max(SilentDb, 40 * Math.Log10(share));
    }
}

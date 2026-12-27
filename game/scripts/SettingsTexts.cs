using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>The texts of the Settings screen: the volumes and the gameplay options.</summary>
public static class SettingsTexts
{
    public const string Title = "Settings";

    public const string Body = "Up and Down pick a line, Left and Right change it. Saved when you leave this screen.";

    public const string SoundHeading = "Sound";

    public const string GameplayHeading = "Gameplay";

    public const string DriftName = "Drift (Ctrl)";

    public const string HullBarsName = "Hull bars";

    public const string LegendName = "Legend at start";

    public const string CameraName = "Camera lead";

    public static string VolumeName(VolumeChannel channel)
    {
        return channel switch
        {
            VolumeChannel.Effects => "Effects",
            VolumeChannel.Music => "Music",
            _ => "Master",
        };
    }

    public static string Percent(int percent)
    {
        return $"{percent} %";
    }

    public static string DriftOption(bool toggle)
    {
        return toggle ? "Toggle" : "Hold";
    }

    public static string HullBarsOption(HullBarChoice choice)
    {
        return choice switch
        {
            HullBarChoice.Enemies => "Enemies",
            HullBarChoice.Player => "Player",
            HullBarChoice.None => "None",
            _ => "All",
        };
    }

    public static string LegendOption(bool shown)
    {
        return shown ? "Shown" : "Hidden";
    }

    public static string CameraOption(bool leads)
    {
        return leads ? "On" : "Off";
    }
}

using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The audio buses of game/default_bus_layout.tres: Effects and Music both feed Master, which ends in a hard limiter
/// so many sounds at once do not clip. The Settings screen sets their volumes (<see cref="Apply"/>).
/// </summary>
public static class AudioBuses
{
    public const string Master = "Master";

    public const string Effects = "Effects";

    public const string Music = "Music";

    public static string NameOf(VolumeChannel channel)
    {
        return channel switch
        {
            VolumeChannel.Effects => Effects,
            VolumeChannel.Music => Music,
            _ => Master,
        };
    }

    /// <summary>Sets each bus to its volume (<see cref="VolumeCurve"/>); a volume of 0 mutes the bus.</summary>
    public static void Apply(PlayerSettings settings)
    {
        foreach (var channel in System.Enum.GetValues<VolumeChannel>())
        {
            var index = AudioServer.GetBusIndex(NameOf(channel));
            if (index < 0)
            {
                GD.PushError($"The audio bus {NameOf(channel)} is missing from default_bus_layout.tres; its volume is not set.");
                continue;
            }

            var percent = settings.Volume(channel);
            AudioServer.SetBusVolumeDb(index, (float)VolumeCurve.Decibels(percent));
            AudioServer.SetBusMute(index, percent <= PlayerSettings.MinVolume);
        }
    }
}

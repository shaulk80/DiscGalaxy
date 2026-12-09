namespace DiscGalaxy.Game;

/// <summary>
/// The audio buses of game/default_bus_layout.tres: Effects and Music both feed Master, which ends in a hard limiter
/// so many sounds at once do not clip. The Settings screen (M6 task 6a) sets their volumes.
/// </summary>
public static class AudioBuses
{
    public const string Master = "Master";

    public const string Effects = "Effects";

    public const string Music = "Music";
}

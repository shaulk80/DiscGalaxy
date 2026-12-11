using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One music track of game/data/music.json: how loud it plays and on which screens. It loops; its file is named by
/// its id, in the sound folder (decision 0019).
/// </summary>
/// <param name="Id">The track's name and its file's name without the extension.</param>
/// <param name="VolumeDb">Its loudness in decibels on the Music bus; 0 plays the file as it is, below 0 quieter.</param>
/// <param name="Screens">The names of the screens it plays on (<see cref="Screen"/>), at least one.</param>
public sealed record MusicTrack(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("volumeDb"), JsonRequired] double VolumeDb,
    [property: JsonPropertyName("screens"), JsonRequired] IReadOnlyList<string> Screens)
{
    public bool PlaysOn(Screen screen)
    {
        return Screens.Contains(screen.ToString());
    }

    /// <param name="name">How error messages name this object, such as "tracks[1]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Finite($"{name}.volumeDb", VolumeDb)
            ?? ScreensError($"{name}.screens");
    }

    private string? ScreensError(string name)
    {
        // "screens": null passes JsonRequired, so it can be null here despite its type.
        if (Screens is null || Screens.Count == 0)
        {
            return $"'{name}' must be a list of at least one screen.";
        }

        var names = Enum.GetNames<Screen>();
        var unknown = Screens.FirstOrDefault(screen => !names.Contains(screen));
        return unknown is null ? null : $"'{name}' names '{unknown}', which is not a screen ({string.Join(", ", names)}).";
    }
}

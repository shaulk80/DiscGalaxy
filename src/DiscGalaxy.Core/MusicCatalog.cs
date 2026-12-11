using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The music, loaded from game/data/music.json (decisions 0004 and 0019): which track plays on which screen, and how
/// long one track takes to fade into the next when the screen changes.
/// </summary>
/// <param name="Tracks">The tracks, at least one, each with its own id; a screen belongs to one track at most.</param>
/// <param name="CrossfadeSeconds">How long the old track fades out while the new one fades in.</param>
public sealed record MusicCatalog(
    [property: JsonPropertyName("tracks"), JsonRequired] IReadOnlyList<MusicTrack> Tracks,
    [property: JsonPropertyName("crossfadeSeconds"), JsonRequired] double CrossfadeSeconds)
{
    public static Result<MusicCatalog> Parse(string json)
    {
        return TuningData.Parse<MusicCatalog>(json, "Music data", catalog => catalog.Error());
    }

    /// <summary>The track that plays on the screen, or null for a screen without music.</summary>
    public MusicTrack? TrackFor(Screen screen)
    {
        return Tracks.FirstOrDefault(track => track.PlaysOn(screen));
    }

    private string? Error()
    {
        // "tracks": null passes JsonRequired, so it can be null here despite its type.
        if (Tracks is null || Tracks.Count == 0)
        {
            return "'tracks' must be a list of at least one track.";
        }

        return DataChecks.Entries("tracks", Tracks, (track, name) => track.Error(name))
            ?? DataChecks.NonNegative("crossfadeSeconds", CrossfadeSeconds)
            ?? RepeatError();
    }

    private string? RepeatError()
    {
        var id = Tracks.GroupBy(track => track.Id).FirstOrDefault(group => group.Count() > 1);
        if (id is not null)
        {
            return $"The id '{id.Key}' is used by more than one track.";
        }

        var screen = Tracks.SelectMany(track => track.Screens.Distinct()).GroupBy(name => name).FirstOrDefault(group => group.Count() > 1);
        return screen is null ? null : $"The screen '{screen.Key}' is named by more than one track.";
    }
}

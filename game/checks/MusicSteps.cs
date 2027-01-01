using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// The music part of the shell flow check: on every screen the router's music player plays one of the tracks
/// game/data/music.json names for it when its file is there, and no fight gets the track of the fight before it.
/// </summary>
public sealed class MusicSteps
{
    private readonly ScreenRouter _router;

    private MusicCatalog? _catalog;

    private Screen? _lastScreen;

    private string? _lastFightTrack;

    public MusicSteps(ScreenRouter router)
    {
        _router = router;
    }

    public bool Prepare()
    {
        var catalog = DataFiles.LoadMusic();
        _catalog = catalog.Value;
        return CheckTools.Report(catalog.IsSuccess, $"Music: the data loads ({catalog.Error ?? $"{catalog.Value?.Tracks.Count} tracks"}).");
    }

    public bool Expect(Screen screen)
    {
        var entered = screen != _lastScreen;
        _lastScreen = screen;
        return ExpectATrackOf(screen) && (screen != Screen.Arena || ExpectFightTrack(entered));
    }

    private bool ExpectATrackOf(Screen screen)
    {
        var music = _router.Music;
        var tracks = _catalog?.TracksFor(screen) ?? [];
        var current = music?.CurrentTrack;
        var isOneOfThem = tracks.Count == 0 ? current is null : tracks.Any(track => track.Id == current);
        if (music is null || !isOneOfThem)
        {
            var expected = tracks.Count == 0 ? "none" : string.Join(" or ", tracks.Select(track => track.Id));
            return CheckTools.Report(false, $"Music: on {screen} the track is {current ?? "none"}, expected {expected}.");
        }

        if (music.HasFile && !music.IsPlaying)
        {
            return CheckTools.Report(false, $"Music: on {screen} the track {current} has a file but does not play.");
        }

        var how = current is null ? "no music" : music.HasFile ? "playing" : "silent, no file yet";
        return CheckTools.Report(true, $"Music: on {screen} the track is {current ?? "none"} ({how}).");
    }

    /// <summary>A new fight has another track than the last one, unless there is only one; a fight keeps its track to its end.</summary>
    private bool ExpectFightTrack(bool entered)
    {
        var last = _lastFightTrack;
        var current = _router.Music?.CurrentTrack;
        _lastFightTrack = current;
        if (last is null)
        {
            return true;
        }

        var changes = entered && _catalog?.TracksFor(Screen.Arena).Count > 1;
        return CheckTools.Report(current != last == changes, $"Music: {(entered ? "a new fight" : "the same fight")} after {last} plays {current}.");
    }
}

namespace DiscGalaxy.Core;

/// <summary>
/// Which track plays as the screens change (decision 0074): a track plays on across the screens it belongs to; a screen
/// it does not belong to gets a random one of its own tracks, but never the one it got the time before.
/// </summary>
public sealed class MusicRotation
{
    private readonly MusicCatalog _catalog;

    private readonly Random _random;

    private readonly Dictionary<Screen, int> _lastDrawn = [];

    public MusicRotation(MusicCatalog catalog, Random random)
    {
        _catalog = catalog;
        _random = random;
    }

    /// <summary>The track that plays now, or null for silence.</summary>
    public MusicTrack? Current { get; private set; }

    /// <summary>Moves to the screen and returns its track, or null for a screen without music.</summary>
    public MusicTrack? MoveTo(Screen screen)
    {
        if (Current?.PlaysOn(screen) != true)
        {
            Current = Draw(screen);
        }

        return Current;
    }

    /// <summary>Goes silent, so the next screen draws a track anew.</summary>
    public void Stop()
    {
        Current = null;
    }

    private MusicTrack? Draw(Screen screen)
    {
        var tracks = _catalog.TracksFor(screen);
        if (tracks.Count == 0)
        {
            return null;
        }

        int? last = _lastDrawn.TryGetValue(screen, out var drawn) ? drawn : null;
        var index = FreshDraw.Next(tracks.Count, last, _random);
        _lastDrawn[screen] = index;
        return tracks[index];
    }
}

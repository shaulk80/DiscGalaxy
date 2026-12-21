using System;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>
/// The art values every painter draws with (decision 0049), read from the art folder once and kept until they are
/// reloaded, so <see cref="ArtReloader"/> can change them in the running fight.
/// </summary>
public static class ArtStore
{
    private static ArtLooks? _current;

    /// <summary>The folder the art files are read from; the art reload check sets its own, so it never edits the game's.</summary>
    public static string Folder { get; set; } = DataFiles.ArtFolder;

    /// <summary>
    /// The values in effect, loaded on first use. A fight does not start without them (<see cref="Load"/>), so nothing
    /// is drawn with made-up values; it throws when the files are bad, since a painter has no way to hand on an error.
    /// </summary>
    public static ArtLooks Current
    {
        get
        {
            var loaded = Load();
            return loaded.Value ?? throw new InvalidOperationException(loaded.Error);
        }
    }

    /// <summary>The values in effect; reads the files when none are yet.</summary>
    public static Result<ArtLooks> Load()
    {
        return _current is null ? Reload() : Result<ArtLooks>.Ok(_current);
    }

    /// <summary>Reads the files again; when one is bad, the values in effect stay and the error is given back.</summary>
    public static Result<ArtLooks> Reload()
    {
        var art = DataFiles.LoadArt(Folder);
        if (art.Value is null)
        {
            return Result<ArtLooks>.Fail(art.Error ?? "Art data did not load.");
        }

        _current = ArtLooks.From(art.Value);
        return Result<ArtLooks>.Ok(_current);
    }
}

using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The player's settings for the session: loaded from their file at start and put into effect at once (the bus
/// volumes; each fight takes the gameplay options as it starts), changed live by the Settings screen, and saved when they changed. A file that cannot be read or written is
/// logged and the game goes on with the settings it has.
/// </summary>
public sealed class SettingsStore
{
    private readonly string _path;

    private bool _unsaved;

    private SettingsStore(string path, PlayerSettings current)
    {
        _path = path;
        Current = current;
    }

    public PlayerSettings Current { get; private set; }

    /// <summary>Loads the file (the defaults when it is missing or unreadable) and applies it.</summary>
    public static SettingsStore Load(string path)
    {
        var loaded = SettingsFile.Load(path);
        if (loaded.Value is null)
        {
            GD.PushWarning($"{loaded.Error} The game starts with the default settings.");
        }

        var store = new SettingsStore(path, loaded.Value ?? PlayerSettings.Defaults);
        AudioBuses.Apply(store.Current);
        GD.Print($"DiscGalaxy: settings from {path}: {store.Current}.");
        return store;
    }

    /// <summary>Puts the changed settings into effect; they are saved by <see cref="SaveIfChanged"/>.</summary>
    public void Change(PlayerSettings settings)
    {
        Current = settings;
        _unsaved = true;
        AudioBuses.Apply(settings);
    }

    public void SaveIfChanged()
    {
        if (!_unsaved)
        {
            return;
        }

        var saved = SettingsFile.Save(_path, Current);
        if (!saved.IsSuccess)
        {
            GD.PushError($"{saved.Error} The settings stay as they are for this session.");
            return;
        }

        _unsaved = false;
        GD.Print($"DiscGalaxy: settings saved to {_path}.");
    }
}

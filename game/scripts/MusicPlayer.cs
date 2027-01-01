using System;
using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Plays the music of game/data/music.json on the Music bus: a screen's track loops, and when the screen changes to one
/// with another track, drawn by <see cref="MusicRotation"/> (each fight gets its own), the old track fades out while the
/// new one fades in from its start (<see cref="Crossfade"/>).
/// Two players take turns, so each fade has one to fade out and one to fade in. A track whose file is missing stays
/// silent and is logged. The music plays on in the tactical pause.
/// </summary>
public partial class MusicPlayer : Node
{
    private readonly Dictionary<string, AudioStream> _streams = [];

    private readonly AudioStreamPlayer[] _players = [new() { Name = "TrackA" }, new() { Name = "TrackB" }];

    private MusicRotation? _rotation;

    private double _crossfadeSeconds;

    private int _active;

    private Tween? _fade;

    /// <summary>The id of the track for the current screen, or null for silence; read by the checks.</summary>
    public string? CurrentTrack => _rotation?.Current?.Id;

    /// <summary>True while the current track's file plays; read by the checks.</summary>
    public bool IsPlaying => _players[_active].Playing;

    /// <summary>True when the current track has a file to play; read by the checks.</summary>
    public bool HasFile => CurrentTrack is { } id && _streams.ContainsKey(id);

    /// <summary>Loads the file of each track of the data; a track without one stays silent.</summary>
    public void Load(MusicCatalog catalog)
    {
        ProcessMode = ProcessModeEnum.Always;
        _rotation = new MusicRotation(catalog, Random.Shared);
        _crossfadeSeconds = catalog.CrossfadeSeconds;
        foreach (var player in _players)
        {
            player.Bus = AudioBuses.Music;
            AddChild(player);
        }

        foreach (var track in catalog.Tracks)
        {
            if (SoundFiles.Load(track.Id, loop: true) is { } stream)
            {
                _streams[track.Id] = stream;
            }
        }
    }

    /// <summary>
    /// Stops the music at once and lets go of the tracks' files. The audio server frees a stopped track's playback
    /// at its next mix, so the game waits a moment after this before it quits, or Godot reports the files as leaked.
    /// </summary>
    public void StopAll()
    {
        _fade?.Kill();
        _rotation?.Stop();
        foreach (var player in _players)
        {
            player.Stop();
            player.Stream = null;
        }

        _streams.Clear();
    }

    /// <summary>Fades to a track of the screen, unless the one already playing belongs to it too.</summary>
    public void Show(Screen screen)
    {
        var playing = CurrentTrack;
        var track = _rotation?.MoveTo(screen);
        if (track?.Id == playing)
        {
            return;
        }

        if (track is not null)
        {
            GD.Print($"DiscGalaxy: music {track.Id}.");
        }

        // Fades out from where it is now, so a change in the middle of a fade does not jump in loudness.
        var fadingOut = _players[_active];
        _fade?.Kill();
        var fadingOutDb = (double)fadingOut.VolumeDb;
        _active = 1 - _active;
        var fadingIn = _players[_active];
        fadingIn.Stop();
        if (track is not null && _streams.TryGetValue(track.Id, out var stream))
        {
            fadingIn.Stream = stream;
            fadingIn.VolumeDb = (float)VolumeCurve.SilentDb;
            fadingIn.Play();
        }

        FadeBetween(fadingOut, fadingOutDb, fadingIn, track?.VolumeDb ?? 0);
    }

    private void FadeBetween(AudioStreamPlayer fadingOut, double fadingOutDb, AudioStreamPlayer fadingIn, double fadingInDb)
    {
        if (_crossfadeSeconds <= 0)
        {
            SetFade(fadingOut, fadingOutDb, fadingIn, fadingInDb, 1);
            return;
        }

        _fade = CreateTween();
        _fade.TweenMethod(Callable.From<double>(progress => SetFade(fadingOut, fadingOutDb, fadingIn, fadingInDb, progress)), 0.0, 1.0, _crossfadeSeconds);
    }

    private static void SetFade(AudioStreamPlayer fadingOut, double fadingOutDb, AudioStreamPlayer fadingIn, double fadingInDb, double progress)
    {
        fadingIn.VolumeDb = (float)(fadingInDb + Crossfade.Decibels(Crossfade.FadeIn(progress)));
        fadingOut.VolumeDb = (float)(fadingOutDb + Crossfade.Decibels(Crossfade.FadeOut(progress)));
        if (progress >= 1)
        {
            fadingOut.Stop();
        }
    }
}

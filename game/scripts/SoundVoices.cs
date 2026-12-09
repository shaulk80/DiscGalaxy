using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The voices of one sound of game/data/sounds.json on the Effects bus: as many players as the sound has voices,
/// taken in turn, so a play past them cuts the oldest and rapid fire never piles up. Each play gets its own random
/// pitch within the sound's spread. A positional sound is placed where it happened, quieter with distance from the
/// camera and panned to its side; the ship's own sounds are heard at full volume in the middle. A loop has one voice
/// that plays on until stopped; a second start while it plays changes nothing.
/// </summary>
public sealed class SoundVoices
{
    /// <summary>Hearing distance of a sound that is not positional: farther than any arena reaches.</summary>
    private const float Everywhere = 1e7f;

    private readonly SoundParameters _sound;

    private readonly AudioStreamPlayer2D[] _players;

    private int _next;

    /// <param name="host">The node the players are added under; it must not be a 2D node, so their positions are arena positions.</param>
    /// <param name="hearingDistance">Pixels from the camera at which a positional sound fades out (<see cref="SoundCatalog.HearingDistance"/>).</param>
    public SoundVoices(Node host, SoundParameters sound, AudioStream stream, double hearingDistance)
    {
        _sound = sound;
        var count = sound.Loop ? 1 : sound.Voices;
        _players = new AudioStreamPlayer2D[count];
        for (var index = 0; index < count; index++)
        {
            _players[index] = Create(sound, stream, hearingDistance, index);
            host.AddChild(_players[index]);
        }
    }

    /// <summary>True while any voice plays; a loop plays from its start until its stop.</summary>
    public bool Playing => System.Array.Exists(_players, player => player.Playing);

    public void Play(Vector2 position)
    {
        var player = _players[_next];
        if (_sound.Loop && player.Playing)
        {
            return;
        }

        _next = (_next + 1) % _players.Length;
        player.Position = position;
        player.PitchScale = Pitch(_sound.PitchSpread);
        player.Play();
    }

    public void Stop()
    {
        foreach (var player in _players)
        {
            player.Stop();
        }
    }

    /// <summary>A pitch scale from 1/(1+spread) to 1+spread, evenly on a log scale, so higher and lower are as likely.</summary>
    private static float Pitch(double spread)
    {
        return (float)System.Math.Pow(1 + spread, GD.RandRange(-1.0, 1.0));
    }

    private static AudioStreamPlayer2D Create(SoundParameters sound, AudioStream stream, double hearingDistance, int index)
    {
        return new AudioStreamPlayer2D
        {
            Name = $"{sound.Id}-{index}",
            Stream = stream,
            Bus = AudioBuses.Effects,
            VolumeDb = (float)sound.VolumeDb,
            MaxDistance = sound.Positional ? (float)hearingDistance : Everywhere,
            Attenuation = sound.Positional ? 1 : 0,
            PanningStrength = sound.Positional ? 1 : 0,
        };
    }
}

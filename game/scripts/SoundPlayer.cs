using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Plays the sounds a fight step asks for (<see cref="FightSounds.Of"/>): one player per sound of the data
/// (game/data/sounds.json), its file res://sounds/&lt;id&gt;.ogg (decision 0019), at its volume, with its number of
/// voices, and a random pitch for each play within its spread. A sound whose file is missing stays silent and is
/// logged. Not positional yet (M6 task 5).
/// </summary>
public partial class SoundPlayer : Node
{
    private const string Folder = "res://sounds";

    private readonly Dictionary<string, AudioStreamPlayer> _players = [];

    /// <summary>How many sounds of the data have a file; read by the checks.</summary>
    public int Loaded => _players.Count;

    /// <summary>Makes a player for each sound of the data that has a file.</summary>
    public void Load(SoundCatalog catalog)
    {
        foreach (var sound in catalog.Sounds)
        {
            var path = Folder.PathJoin($"{sound.Id}.ogg");
            var stream = ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
            if (stream is null)
            {
                GD.PushWarning($"Cannot load the sound {path}; '{sound.Id}' stays silent.");
                continue;
            }

            var player = Create(sound, stream);
            AddChild(player);
            _players[sound.Id] = player;
        }
    }

    public void Play(IReadOnlyList<SoundCue> cues)
    {
        foreach (var cue in cues)
        {
            if (_players.TryGetValue(cue.Sound, out var player))
            {
                player.Play();
            }
        }
    }

    /// <summary>A player for one sound; the randomizer shifts the pitch of each play on its own, so overlapping plays keep theirs.</summary>
    private static AudioStreamPlayer Create(SoundParameters sound, AudioStream stream)
    {
        var randomizer = new AudioStreamRandomizer { RandomPitch = 1 + (float)sound.PitchSpread };
        randomizer.AddStream(-1, stream);
        return new AudioStreamPlayer
        {
            Name = sound.Id,
            Stream = randomizer,
            VolumeDb = (float)sound.VolumeDb,
            MaxPolyphony = sound.Voices,
        };
    }
}

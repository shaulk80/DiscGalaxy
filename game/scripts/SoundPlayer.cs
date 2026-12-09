using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Plays the sounds a fight step asks for (<see cref="FightSounds.Of"/>): the voices of each sound of the data
/// (game/data/sounds.json, <see cref="SoundVoices"/>), its file res://sounds/&lt;id&gt;.ogg (decision 0019). A sound whose
/// file is missing stays silent and is logged. It stops with the world in the tactical pause, so a loop holds and goes
/// on after it.
/// </summary>
public partial class SoundPlayer : Node
{
    private const string Folder = "res://sounds";

    private readonly Dictionary<string, SoundVoices> _sounds = [];

    private double _heavyRoundDamage;

    /// <summary>How many sounds of the data have a file; read by the checks.</summary>
    public int Loaded => _sounds.Count;

    /// <summary>Makes the voices of each sound of the data that has a file.</summary>
    public void Load(SoundCatalog catalog)
    {
        ProcessMode = ProcessModeEnum.Pausable;
        _heavyRoundDamage = catalog.HeavyRoundDamage;
        foreach (var sound in catalog.Sounds)
        {
            if (LoadStream(sound) is { } stream)
            {
                _sounds[sound.Id] = new SoundVoices(this, sound, stream, catalog.HearingDistance);
            }
        }
    }

    /// <summary>Plays or stops the sounds of the fight step.</summary>
    public void Play(FightStep step)
    {
        foreach (var cue in FightSounds.Of(step, _heavyRoundDamage))
        {
            if (!_sounds.TryGetValue(cue.Sound, out var voices))
            {
                continue;
            }

            if (cue.Stops)
            {
                voices.Stop();
            }
            else
            {
                voices.Play(cue.Position.ToGodot());
            }
        }
    }

    /// <summary>True while the sound plays; read by the checks for the loops.</summary>
    public bool IsPlaying(string id)
    {
        return _sounds.TryGetValue(id, out var voices) && voices.Playing;
    }

    /// <summary>The sound's file, set to loop when the data says so; null, logged, when it is missing.</summary>
    private static AudioStream? LoadStream(SoundParameters sound)
    {
        var path = Folder.PathJoin($"{sound.Id}.ogg");
        var stream = ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
        if (stream is null)
        {
            GD.PushWarning($"Cannot load the sound {path}; '{sound.Id}' stays silent.");
            return null;
        }

        if (stream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = sound.Loop;
        }
        else if (sound.Loop)
        {
            GD.PushWarning($"The sound {path} is not Ogg Vorbis, so '{sound.Id}' plays once instead of looping.");
        }

        return stream;
    }
}

using Godot;

namespace DiscGalaxy.Game;

/// <summary>The sound and music files, res://sounds/&lt;id&gt;.ogg (decision 0019), shared by the sound and the music player.</summary>
public static class SoundFiles
{
    private const string Folder = "res://sounds";

    /// <summary>The file of the sound or track, set to loop or not; null, logged, when it is missing.</summary>
    public static AudioStream? Load(string id, bool loop)
    {
        var path = Folder.PathJoin($"{id}.ogg");
        var stream = ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
        if (stream is null)
        {
            GD.PushWarning($"Cannot load the sound {path}; '{id}' stays silent.");
            return null;
        }

        if (stream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = loop;
        }
        else if (loop)
        {
            GD.PushWarning($"The sound {path} is not Ogg Vorbis, so '{id}' plays once instead of looping.");
        }

        return stream;
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// What the player sets on the Settings screen, the volumes and the gameplay options (decision 0065), saved between
/// sessions in the user folder (decision 0020). A value missing from the file keeps its default, and a volume out of
/// range is taken as the nearest end, so an old or hand-edited file still loads.
/// </summary>
/// <param name="MasterVolume">Percent, 0 to 100, of every sound.</param>
/// <param name="EffectsVolume">Percent, 0 to 100, of the sound effects.</param>
/// <param name="MusicVolume">Percent, 0 to 100, of the music.</param>
/// <param name="DriftToggle">A press of the drift key starts or ends the drift; otherwise the ship drifts while the key is held (<see cref="DriftKey"/>).</param>
/// <param name="HullBars">Which ships show a hull bar in the fight.</param>
/// <param name="ShowLegend">The legend shows as a fight starts; F1 hides and shows it either way.</param>
/// <param name="CameraLead">The arena's view shifts toward the mouse (<see cref="CameraMode"/>).</param>
public sealed record PlayerSettings(
    [property: JsonPropertyName("masterVolume")] int MasterVolume = PlayerSettings.MaxVolume,
    [property: JsonPropertyName("effectsVolume")] int EffectsVolume = PlayerSettings.MaxVolume,
    [property: JsonPropertyName("musicVolume")] int MusicVolume = PlayerSettings.MaxVolume,
    [property: JsonPropertyName("driftToggle")] bool DriftToggle = false,
    [property: JsonPropertyName("hullBars"), JsonConverter(typeof(HullBarChoiceConverter))] HullBarChoice HullBars = HullBarChoice.All,
    [property: JsonPropertyName("showLegend")] bool ShowLegend = false,
    [property: JsonPropertyName("cameraLead")] bool CameraLead = true)
{
    public const int MinVolume = 0;

    public const int MaxVolume = 100;

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>The settings of a first start: every volume full, drift while the key is held, all hull bars, the legend hidden, the camera leading.</summary>
    public static PlayerSettings Defaults { get; } = new();

    /// <summary>Reads a saved settings file; fails only when it is not settings JSON at all.</summary>
    public static Result<PlayerSettings> Parse(string json)
    {
        var parsed = TuningData.Parse<PlayerSettings>(json, "Settings file", _ => null);
        return parsed.Value is null ? parsed : Result<PlayerSettings>.Ok(parsed.Value.Clamped());
    }

    /// <summary>The text of the settings file.</summary>
    public string ToJson()
    {
        return JsonSerializer.Serialize(this, WriteOptions);
    }

    public int Volume(VolumeChannel channel)
    {
        return channel switch
        {
            VolumeChannel.Effects => EffectsVolume,
            VolumeChannel.Music => MusicVolume,
            _ => MasterVolume,
        };
    }

    /// <summary>These settings with one volume changed; a percent out of range is taken as the nearest end.</summary>
    public PlayerSettings WithVolume(VolumeChannel channel, int percent)
    {
        var volume = ClampVolume(percent);
        return channel switch
        {
            VolumeChannel.Effects => this with { EffectsVolume = volume },
            VolumeChannel.Music => this with { MusicVolume = volume },
            _ => this with { MasterVolume = volume },
        };
    }

    private PlayerSettings Clamped()
    {
        return this with
        {
            MasterVolume = ClampVolume(MasterVolume),
            EffectsVolume = ClampVolume(EffectsVolume),
            MusicVolume = ClampVolume(MusicVolume),
        };
    }

    private static int ClampVolume(int percent)
    {
        return Math.Clamp(percent, MinVolume, MaxVolume);
    }
}

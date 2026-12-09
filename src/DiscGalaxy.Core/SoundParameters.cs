using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One sound of game/data/sounds.json: the event it sounds, how loud, how much each play's pitch varies, and how
/// many plays may overlap. Its file is named by its id, in the sound folder (decision 0019).
/// </summary>
/// <param name="Id">The sound's name, as <see cref="FightSounds"/> asks for it, and its file's name without the extension.</param>
/// <param name="VolumeDb">Its loudness in decibels; 0 plays the file as it is, below 0 quieter.</param>
/// <param name="PitchSpread">Each play's pitch is shifted at random by up to this share either way, so repeats do not sound alike; 0 for none.</param>
/// <param name="Voices">How many plays may sound at once; a new play past them cuts the oldest.</param>
public sealed record SoundParameters(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("volumeDb"), JsonRequired] double VolumeDb,
    [property: JsonPropertyName("pitchSpread"), JsonRequired] double PitchSpread,
    [property: JsonPropertyName("voices"), JsonRequired] int Voices)
{
    /// <summary>A pitch shift past this share would turn a sound into another one.</summary>
    public const double MaxPitchSpread = 0.5;

    /// <param name="name">How error messages name this object, such as "sounds[2]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Finite($"{name}.volumeDb", VolumeDb)
            ?? PitchError($"{name}.pitchSpread")
            ?? DataChecks.AtLeast($"{name}.voices", Voices, 1);
    }

    private string? PitchError(string name)
    {
        if (double.IsFinite(PitchSpread) && PitchSpread >= 0 && PitchSpread <= MaxPitchSpread)
        {
            return null;
        }

        return $"'{name}' must be a number from 0 to {MaxPitchSpread}.";
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One sound of game/data/sounds.json: the event it sounds, how loud, how much each play's pitch varies, how many
/// plays may overlap, whether it loops and whether it is heard from where it happened. Its file is named by its id,
/// in the sound folder (decision 0019).
/// </summary>
/// <param name="Id">The sound's name, as <see cref="FightSounds"/> asks for it, and its file's name without the extension.</param>
/// <param name="VolumeDb">Its loudness in decibels; 0 plays the file as it is, below 0 quieter.</param>
/// <param name="PitchSpread">Each play's pitch is shifted at random by up to this share either way, so repeats do not sound alike; 0 for none.</param>
/// <param name="Voices">How many plays may sound at once; a new play past them cuts the oldest.</param>
/// <param name="Loop">True for a sound that plays on until it is stopped (the beam, the afterburner); one voice, at the ship.</param>
/// <param name="Positional">
/// True for a sound heard from where it happened: quieter with distance from the camera, panned to its side. False
/// for the ship's own sounds, heard at full volume in the middle.
/// </param>
public sealed record SoundParameters(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("volumeDb"), JsonRequired] double VolumeDb,
    [property: JsonPropertyName("pitchSpread"), JsonRequired] double PitchSpread,
    [property: JsonPropertyName("voices"), JsonRequired] int Voices,
    [property: JsonPropertyName("loop")] bool Loop = false,
    [property: JsonPropertyName("positional")] bool Positional = false)
{
    /// <summary>A pitch shift past this share would turn a sound into another one.</summary>
    public const double MaxPitchSpread = 0.5;

    /// <param name="name">How error messages name this object, such as "sounds[2]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Finite($"{name}.volumeDb", VolumeDb)
            ?? PitchError($"{name}.pitchSpread")
            ?? DataChecks.AtLeast($"{name}.voices", Voices, 1)
            ?? LoopError(name);
    }

    private string? PitchError(string name)
    {
        if (double.IsFinite(PitchSpread) && PitchSpread >= 0 && PitchSpread <= MaxPitchSpread)
        {
            return null;
        }

        return $"'{name}' must be a number from 0 to {MaxPitchSpread}.";
    }

    /// <summary>A loop plays on at the spot where it started, so it would fall behind the moving ship if it were positional.</summary>
    private string? LoopError(string name)
    {
        return Loop && Positional ? $"'{name}' loops, so it cannot be positional." : null;
    }
}

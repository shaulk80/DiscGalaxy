using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>Every sound the game plays and how, loaded from game/data/sounds.json (decisions 0004 and 0019).</summary>
/// <param name="Sounds">The sounds, at least one, each with its own id.</param>
/// <param name="HeavyRoundDamage">
/// A hostile round of this damage and up sounds as a heavy gun (<see cref="FightSounds.HeavyGun"/>), as it looks a
/// fireball from the same damage (FireballArt); a round of the ship's sounds as its heavy cannon
/// (<see cref="FightSounds.HeavyCannon"/>).
/// </param>
/// <param name="HearingDistance">Pixels from the camera's center at which a positional sound fades to silence.</param>
public sealed record SoundCatalog(
    [property: JsonPropertyName("sounds"), JsonRequired] IReadOnlyList<SoundParameters> Sounds,
    [property: JsonPropertyName("heavyRoundDamage"), JsonRequired] double HeavyRoundDamage,
    [property: JsonPropertyName("hearingDistance"), JsonRequired] double HearingDistance)
{
    public static Result<SoundCatalog> Parse(string json)
    {
        return TuningData.Parse<SoundCatalog>(json, "Sound data", catalog => catalog.Error());
    }

    /// <summary>The sound with that id, or null when the data has none.</summary>
    public SoundParameters? Find(string id)
    {
        return Sounds.FirstOrDefault(sound => sound.Id == id);
    }

    private string? Error()
    {
        // "sounds": null passes JsonRequired, so it can be null here despite its type.
        if (Sounds is null || Sounds.Count == 0)
        {
            return "'sounds' must be a list of at least one sound.";
        }

        var error = DataChecks.Entries("sounds", Sounds, (sound, name) => sound.Error(name))
            ?? DataChecks.Positive("heavyRoundDamage", HeavyRoundDamage)
            ?? DataChecks.Positive("hearingDistance", HearingDistance);
        if (error is not null)
        {
            return error;
        }

        var repeated = Sounds.GroupBy(sound => sound.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? null : $"The id '{repeated.Key}' is used by more than one sound.";
    }
}

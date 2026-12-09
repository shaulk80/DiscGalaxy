namespace DiscGalaxy.Core;

/// <summary>
/// The sounds of a fight step, from what Core reports it did: the ship's autocannon rounds, the hits of its rounds
/// and missiles on the targets and the hits on the ship, and every break-up, the ship's included. A beam's hits sound
/// through its own loop (M6 task 5), not one by one each step. The ids name sounds in game/data/sounds.json.
/// </summary>
public static class FightSounds
{
    public const string Autocannon = "autocannon";

    public const string Hit = "hit";

    public const string Kill = "kill";

    /// <summary>The ids <see cref="Of"/> asks for, for the data to be checked against.</summary>
    public static readonly IReadOnlyList<string> Ids = [Autocannon, Hit, Kill];

    /// <summary>The sounds in the order the step reports what caused them: shots fired, hits on targets, hits on the ship.</summary>
    public static IReadOnlyList<SoundCue> Of(FightStep step)
    {
        var cues = new List<SoundCue>();
        foreach (var shot in step.Fired)
        {
            if (!shot.IsHostile && shot.Kind == WeaponKind.Cannon)
            {
                cues.Add(new SoundCue(Autocannon, shot.Position));
            }
        }

        foreach (var hit in step.Hits)
        {
            if (TargetHitSound(hit) is { } sound)
            {
                cues.Add(new SoundCue(sound, hit.Position));
            }
        }

        foreach (var hit in step.ShipHits)
        {
            cues.Add(new SoundCue(hit.Destroyed ? Kill : Hit, hit.Position));
        }

        return cues;
    }

    /// <summary>A break-up for the hit that broke a target; a hit for a round or missile on one; nothing for an asteroid, the wall or a beam's step.</summary>
    private static string? TargetHitSound(ShotHit hit)
    {
        if (hit.TargetIndex is null)
        {
            return null;
        }

        if (hit.BrokeTarget)
        {
            return Kill;
        }

        return hit.Weapon == WeaponKind.Beam ? null : Hit;
    }
}

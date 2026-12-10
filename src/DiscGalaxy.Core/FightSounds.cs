namespace DiscGalaxy.Core;

/// <summary>
/// The sounds of a fight step, from what Core reports it did: every round and missile fired (the ship's, the
/// targets' light and heavy guns), the beam and the afterburner as loops from their start to their stop, the shield
/// coming up, a dash, the missiles' blasts, the hits of rounds and missiles on the targets, a raider's discharge where
/// the raider is, the hits on the ship (a strike's too), and every break-up, the ship's included. A beam's hits sound
/// through its loop, not one by one each step; wind-ups and bursts get their sounds in M6 task 5b. The ids name sounds
/// in game/data/sounds.json.
/// </summary>
public static class FightSounds
{
    public const string Autocannon = "autocannon";

    public const string Missile = "missile";

    public const string Beam = "beam";

    public const string Blast = "blast";

    public const string HostileGun = "hostile-gun";

    public const string HeavyGun = "heavy-gun";

    public const string Afterburner = "afterburner";

    public const string Shield = "shield";

    public const string Dash = "dash";

    public const string Hit = "hit";

    public const string Kill = "kill";

    public const string Strike = "strike";

    /// <summary>The ids <see cref="Of"/> asks for, for the data to be checked against.</summary>
    public static readonly IReadOnlyList<string> Ids = [Autocannon, Missile, Beam, Blast, HostileGun, HeavyGun, Afterburner, Shield, Dash, Hit, Kill, Strike];

    /// <summary>The ids that start and stop with a cue, so the data must make them loop.</summary>
    public static readonly IReadOnlyList<string> Loops = [Beam, Afterburner];

    /// <summary>
    /// The sounds in the order the step reports what caused them: shots fired, the step's cues, blasts, hits on
    /// targets, strikes, hits on the ship.
    /// </summary>
    /// <param name="heavyRoundDamage">A hostile round of this damage and up sounds as a heavy gun (<see cref="SoundCatalog.HeavyRoundDamage"/>).</param>
    public static IReadOnlyList<SoundCue> Of(FightStep step, double heavyRoundDamage)
    {
        var cues = new List<SoundCue>();
        cues.AddRange(step.Fired.Select(shot => new SoundCue(ShotSound(shot, heavyRoundDamage), shot.Position)));
        foreach (var cue in step.Cues)
        {
            if (CueSound(cue) is { } sound)
            {
                cues.Add(sound);
            }
        }

        cues.AddRange(step.Blasts.Select(blast => new SoundCue(Blast, blast.Center)));
        foreach (var hit in step.Hits)
        {
            if (TargetHitSound(hit) is { } sound)
            {
                cues.Add(new SoundCue(sound, hit.Position));
            }
        }

        cues.AddRange(step.Strikers.Select(striker => new SoundCue(Strike, step.Fight.Targets[striker].Position)));
        cues.AddRange(step.ShipHits.Select(hit => new SoundCue(hit.Destroyed ? Kill : Hit, hit.Position)));
        return cues;
    }

    /// <summary>The ship's autocannon or missile launch; a target's round by its weight.</summary>
    private static string ShotSound(FiredShot shot, double heavyRoundDamage)
    {
        if (shot.IsHostile)
        {
            return shot.Damage >= heavyRoundDamage ? HeavyGun : HostileGun;
        }

        return shot.Kind == WeaponKind.Missile ? Missile : Autocannon;
    }

    /// <summary>The loops' starts and stops, the shield and the dash; nothing yet for the targets' signals.</summary>
    private static SoundCue? CueSound(FightCue cue)
    {
        return cue.Kind switch
        {
            CueKind.BeamStart => new SoundCue(Beam, cue.Position),
            CueKind.BeamStop => new SoundCue(Beam, cue.Position, Stops: true),
            CueKind.AfterburnerStart => new SoundCue(Afterburner, cue.Position),
            CueKind.AfterburnerStop => new SoundCue(Afterburner, cue.Position, Stops: true),
            CueKind.ShieldUp => new SoundCue(Shield, cue.Position),
            CueKind.Dash => new SoundCue(Dash, cue.Position),
            _ => null,
        };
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

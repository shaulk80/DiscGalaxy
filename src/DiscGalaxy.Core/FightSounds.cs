namespace DiscGalaxy.Core;

/// <summary>
/// The sounds of a fight step, from what Core reports it did: every round, missile and shell fired and every mine laid (the ship's by the sound
/// its weapon names in the data, the targets' too where theirs names one, else by the weight of their shots), each held beam's loop and the afterburner from their start to their stop, the shield
/// coming up, a dash, Overcharge's start and end, Ram's start and its hits on targets, Reflect's start and each round it sends back, the targets' signals (a wind-up by the sound its weapon names, else light or heavy, and a raider's signal before its rush), a mender's link coming on, a target's cloak coming on and going off and its teleport's mark and landing by the sounds its data names,
/// the blasts of missiles (the targets' too, and those shot down), shells (a hostile mortar's too) and mines (the targets' too, and those shot), the hits of rounds and missiles on the targets' hulls and shields, a raider's discharge where
/// the raider is, the hits on the ship's hull and shield (a strike's too), and every break-up, the ship's with its
/// own sound, each pickup taken by its kind, and the exit portal's opening, the ship's charge in it (stopped when it
/// breaks off) and its jump, a loop while the ship is in the star's heat, each of its pulses on a hull, and a hull's impact on the planet. A held beam's hits sound through its loop, not one by one each step, a pulse beam's as a round's; a burst sounds through its rounds. The
/// ids name sounds in game/data/sounds.json.
/// </summary>
public static class FightSounds
{
    /// <summary>A round or shell of the ship's whose weapon names no sound of its own (<see cref="WeaponParameters.Sound"/>).</summary>
    public const string Autocannon = "autocannon";

    /// <summary>A launch of the ship's or a target's whose weapon names no sound of its own.</summary>
    public const string Missile = "missile";

    /// <summary>A mine laid by the ship's or a target's mine layer that names no sound of its own (decision 0038).</summary>
    public const string Mine = "mine";

    /// <summary>The loop of a held beam whose weapon names none of its own (<see cref="BeamShot.Loop"/>).</summary>
    public const string Beam = "beam";

    public const string Blast = "blast";

    public const string HostileGun = "hostile-gun";

    public const string HeavyGun = "heavy-gun";

    public const string Afterburner = "afterburner";

    public const string Shield = "shield";

    public const string Dash = "dash";

    /// <summary>The ship's Overcharge starting.</summary>
    public const string Overcharge = "overcharge";

    /// <summary>The ship's Overcharge running out: the recharge stops for a while.</summary>
    public const string OverchargeEnd = "overcharge-end";

    /// <summary>The ship's Ram starting its lunge.</summary>
    public const string Ram = "ram";

    /// <summary>The ramming ship meeting a target's hull.</summary>
    public const string RamHit = "ram-hit";

    /// <summary>The ship's Reflect raising its reflecting shield.</summary>
    public const string Reflect = "reflect";

    /// <summary>A hostile round bouncing off the ship's reflecting shield, back at its shooter.</summary>
    public const string ReflectHit = "reflect-hit";

    /// <summary>The ship's own round bouncing off a target's branch, back at the ship (decision 0058).</summary>
    public const string BranchReflect = "branch-reflect";

    /// <summary>A round or missile on a target's hull.</summary>
    public const string Hit = "hit";

    /// <summary>The roar around the ship while it is in the star's heat (decision 0073), a loop.</summary>
    public const string StarHeat = "star-heat";

    /// <summary>A pulse of the star's heat on a hull, the ship's or a target's.</summary>
    public const string Burn = "burn";

    /// <summary>A hull, the ship's or a target's, meeting the planet fast enough to be hurt.</summary>
    public const string PlanetImpact = "planet-impact";

    /// <summary>A round or missile on a target's shield.</summary>
    public const string ShieldHit = "shield-hit";

    /// <summary>A target breaking up.</summary>
    public const string Kill = "kill";

    public const string Strike = "strike";

    /// <summary>A light gun's wind-up: a target whose rounds sound as <see cref="HostileGun"/>.</summary>
    public const string WindUp = "wind-up";

    /// <summary>A heavy gun's wind-up: a target whose rounds sound as <see cref="HeavyGun"/>.</summary>
    public const string HeavyWindUp = "heavy-wind-up";

    /// <summary>A raider's signal before its rush, the wind-up of a target without a gun.</summary>
    public const string RaiderSignal = "raider-signal";

    /// <summary>A mender's link to its patient coming on (decision 0048), heard from the mender.</summary>
    public const string MendLink = "mend-link";

    /// <summary>A hostile round or a strike that took hull points from the ship; the star's heat and the planet have their own (<see cref="Burn"/>, <see cref="PlanetImpact"/>).</summary>
    public const string ShipHullHit = "ship-hull-hit";

    /// <summary>A hostile round or a strike that the ship's raised shield took.</summary>
    public const string ShipShieldHit = "ship-shield-hit";

    /// <summary>The ship breaking up.</summary>
    public const string ShipBreakup = "ship-breakup";

    /// <summary>The ship taking an energy pickup.</summary>
    public const string EnergyPickup = "energy-pickup";

    /// <summary>The ship taking a repair pickup.</summary>
    public const string RepairPickup = "repair-pickup";

    /// <summary>The exit portal opening, heard all over the arena.</summary>
    public const string PortalOpen = "portal-open";

    /// <summary>The ship charging in the open portal, a one-shot as long as the charge, cut off when the charge breaks off.</summary>
    public const string PortalCharge = "portal-charge";

    /// <summary>The ship leaving the fight through the portal.</summary>
    public const string PortalJump = "portal-jump";

    /// <summary>The ids <see cref="Of"/> asks for, for the data to be checked against.</summary>
    public static readonly IReadOnlyList<string> Ids =
    [
        Autocannon, Missile, Mine, Beam, Blast, HostileGun, HeavyGun, Afterburner, Shield, Dash, Overcharge, OverchargeEnd, Ram, RamHit, Reflect, ReflectHit, BranchReflect, Hit, ShieldHit, Kill, Strike,
        WindUp, HeavyWindUp, RaiderSignal, MendLink, ShipHullHit, ShipShieldHit, ShipBreakup, EnergyPickup, RepairPickup,
        PortalOpen, PortalCharge, PortalJump, StarHeat, Burn, PlanetImpact,
    ];

    /// <summary>The ids that start and stop with a cue, so the data must make them loop; so must the loop a held beam names in the weapon data.</summary>
    public static readonly IReadOnlyList<string> Loops = [Beam, Afterburner, StarHeat];

    /// <summary>
    /// The sounds in the order the step reports what caused them: shots fired, the step's cues, the pickups taken,
    /// blasts, hostile missiles and mines shot, hits on targets, the ram's hits and the targets' impacts on the planet, the star's heat on targets, strikes, the rounds reflected, hits on the ship.
    /// </summary>
    /// <param name="heavyRoundDamage">A target's round of this damage and up sounds as a heavy gun (<see cref="SoundCatalog.HeavyRoundDamage"/>).</param>
    public static IReadOnlyList<SoundCue> Of(FightStep step, double heavyRoundDamage)
    {
        var cues = new List<SoundCue>();
        cues.AddRange(step.Fired.Select(shot => new SoundCue(ShotSound(shot, heavyRoundDamage), shot.Position)));
        foreach (var cue in step.Cues)
        {
            if (CueSound(cue, step.Fight.Targets, heavyRoundDamage) is { } sound)
            {
                cues.Add(sound);
            }
        }

        cues.AddRange(step.Taken.Select(taken => new SoundCue(taken.Kind == PickupKind.Repair ? RepairPickup : EnergyPickup, taken.Position)));
        cues.AddRange(step.Blasts.Select(blast => new SoundCue(Blast, blast.Center)));
        cues.AddRange(step.ShotDown.Select(shot => new SoundCue(Blast, shot.Position)));
        foreach (var hit in step.Hits)
        {
            if (TargetHitSound(hit) is { } sound)
            {
                cues.Add(new SoundCue(sound, hit.Position));
            }
        }

        cues.AddRange(step.Rams.SelectMany(hit => BodySounds(hit, RamHit)));
        cues.AddRange(step.Crashes.SelectMany(crash => BodySounds(crash, PlanetImpact)));
        cues.AddRange(step.Burns.SelectMany(burn => BodySounds(burn, Burn)));
        cues.AddRange(step.Strikers.Select(striker => new SoundCue(Strike, step.Fight.Targets[striker].Position)));
        cues.AddRange(step.Reflections.Select(reflection => new SoundCue(ReflectHit, reflection.Position)));
        cues.AddRange(step.ShipHits.SelectMany(ShipHitSounds));
        return cues;
    }

    /// <summary>The sound the shot's weapon names; or else the ship's shot by its kind, a target's missile or mine as that, its round or shell by its weight.</summary>
    private static string ShotSound(FiredShot shot, double heavyRoundDamage)
    {
        if (shot.Sound is { } named)
        {
            return named;
        }

        return shot.Kind switch
        {
            WeaponKind.Missile => Missile,
            WeaponKind.Mine => Mine,
            _ when !shot.IsHostile => Autocannon,
            _ => IsHeavy(shot.Damage, heavyRoundDamage) ? HeavyGun : HostileGun,
        };
    }

    /// <summary>The loops' starts and stops, the shield, the dash, the targets' signals, the menders' links, the cloaks and teleports that name a sound and the portal's; nothing for a burst, whose rounds sound.</summary>
    private static SoundCue? CueSound(FightCue cue, IReadOnlyList<ITarget> targets, double heavyRoundDamage)
    {
        return cue.Kind switch
        {
            CueKind.BeamStart => new SoundCue(cue.Sound ?? Beam, cue.Position),
            CueKind.BeamStop => new SoundCue(cue.Sound ?? Beam, cue.Position, Stops: true),
            CueKind.AfterburnerStart => new SoundCue(Afterburner, cue.Position),
            CueKind.AfterburnerStop => new SoundCue(Afterburner, cue.Position, Stops: true),
            CueKind.HeatStart => new SoundCue(StarHeat, cue.Position),
            CueKind.HeatStop => new SoundCue(StarHeat, cue.Position, Stops: true),
            CueKind.ShieldUp => new SoundCue(Shield, cue.Position),
            CueKind.Dash => new SoundCue(Dash, cue.Position),
            CueKind.OverchargeStart => new SoundCue(Overcharge, cue.Position),
            CueKind.OverchargeEnd => new SoundCue(OverchargeEnd, cue.Position),
            CueKind.RamStart => new SoundCue(Ram, cue.Position),
            CueKind.ReflectStart => new SoundCue(Reflect, cue.Position),
            CueKind.PortalOpen => new SoundCue(PortalOpen, cue.Position),
            CueKind.PortalChargeStart => new SoundCue(PortalCharge, cue.Position),
            CueKind.PortalChargeStop => new SoundCue(PortalCharge, cue.Position, Stops: true),
            CueKind.PortalJump => new SoundCue(PortalJump, cue.Position),
            CueKind.WindUp => SignalSound(cue, targets, heavyRoundDamage),
            CueKind.MendStart => new SoundCue(MendLink, cue.Position),
            CueKind.CloakOn or CueKind.CloakOff or CueKind.TeleportMark or CueKind.TeleportIn when cue.Sound is { } named => new SoundCue(named, cue.Position),
            _ => null,
        };
    }

    /// <summary>The wind-up of a gun, mortar, launcher or mine layer by the sound it names, or else by the weight of its shots, or a raider's signal for a target without any; nothing when the cue names no target.</summary>
    private static SoundCue? SignalSound(FightCue cue, IReadOnlyList<ITarget> targets, double heavyRoundDamage)
    {
        if (cue.Source is not { } index || index < 0 || index >= targets.Count)
        {
            return null;
        }

        var sound = targets[index].WindUpSound ?? targets[index].ShotDamage switch
        {
            null => RaiderSignal,
            { } damage when IsHeavy(damage, heavyRoundDamage) => HeavyWindUp,
            _ => WindUp,
        };
        return new SoundCue(sound, cue.Position);
    }

    /// <summary>
    /// A break-up for the hit that broke a target; a hit for a round, missile or pulse on its hull or its shield; nothing
    /// for an asteroid, the wall or a held beam's step. A target's branch has a sound of its own when it sends a round
    /// back, a warning to the pilot, and sounds as a shield when it stops anything else.
    /// </summary>
    private static string? TargetHitSound(ShotHit hit)
    {
        if (hit.Target == HitTarget.Branch && !hit.IsBurn)
        {
            return hit.Weapon == WeaponKind.Cannon ? BranchReflect : ShieldHit;
        }

        if (hit.TargetIndex is null)
        {
            return null;
        }

        if (hit.BrokeTarget)
        {
            return Kill;
        }

        if (hit.IsBurn)
        {
            return null;
        }

        return hit.Target == HitTarget.Shield ? ShieldHit : Hit;
    }

    /// <summary>A ram or an impact on a shield sounds as a shot on it, on a hull by the sound given; a break-up adds its own sound.</summary>
    private static IEnumerable<SoundCue> BodySounds(BodyHit hit, string onHull)
    {
        yield return new SoundCue(hit.Shielded ? ShieldHit : onHull, hit.Position);
        if (hit.BrokeTarget)
        {
            yield return new SoundCue(Kill, hit.Position);
        }
    }

    /// <summary>
    /// As the ship shows a hit: the shield's sound when the raised shield took a part, the hull's when hull points came
    /// off (the star's heat and the planet have sounds of their own there), the break-up instead of the hull's when the hit took the last of them.
    /// </summary>
    private static IEnumerable<SoundCue> ShipHitSounds(ShipHit hit)
    {
        if (hit.IsShielded)
        {
            yield return new SoundCue(ShipShieldHit, hit.Position);
        }

        if (hit.Destroyed)
        {
            yield return new SoundCue(ShipBreakup, hit.Position);
        }
        else if (hit.Damage > hit.Absorbed)
        {
            yield return new SoundCue(HullSound(hit.Source), hit.Position);
        }
    }

    private static string HullSound(DamageSource? source)
    {
        return source?.Attack switch
        {
            ShipAttack.Heat => Burn,
            ShipAttack.Impact => PlanetImpact,
            _ => ShipHullHit,
        };
    }

    private static bool IsHeavy(double damage, double heavyRoundDamage)
    {
        return damage >= heavyRoundDamage;
    }
}

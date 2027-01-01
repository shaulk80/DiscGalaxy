namespace DiscGalaxy.Core;

/// <summary>
/// Finds the cues of a fight step (<see cref="FightCue"/>) that come from comparing the fight before and after it:
/// a beam or an afterburner that began or stopped burning, a shield that came up, a dash that started, a target
/// whose signal began or whose cloak came on or went off, a mender whose link came on, and a target that marked a spot or teleported to it. The bursts come from the guns themselves (<see cref="HostileFireResolved.Bursts"/>).
/// </summary>
public static class FightCues
{
    /// <summary>
    /// For each beam loop (<see cref="Fight.BeamLoops"/>) a start when it burns now and did not before, a stop when it
    /// burned before and does not now; each cue names its loop.
    /// </summary>
    /// <param name="before">The loops that burned in the step before.</param>
    /// <param name="now">The loops that burn in this step.</param>
    /// <param name="ship">Where the ship is now.</param>
    public static IReadOnlyList<FightCue> Beam(IReadOnlyList<string> before, IReadOnlyList<string> now, Vec2 ship)
    {
        return
        [
            .. now.Except(before).Select(loop => new FightCue(CueKind.BeamStart, ship, null, loop)),
            .. before.Except(now).Select(loop => new FightCue(CueKind.BeamStop, ship, null, loop)),
        ];
    }

    /// <summary>A start when the ship got into the star's heat in the step (<see cref="Fight.InHeat"/>), a stop when it left it.</summary>
    /// <param name="ship">Where the ship is now.</param>
    public static IReadOnlyList<FightCue> Heat(bool before, bool now, Vec2 ship)
    {
        return Held(before, now, ship, CueKind.HeatStart, CueKind.HeatStop);
    }

    /// <summary>
    /// The ship's own cues: the afterburner's start and stop, the shield coming up, a dash starting, and its signature
    /// system's start (and Overcharge's end). A decided fight steps no more, so an afterburner that burns in the deciding step stops
    /// with it, and nothing new starts or ends.
    /// </summary>
    /// <param name="before">The ship at the start of the step.</param>
    /// <param name="after">The ship at its end.</param>
    /// <param name="decided">True when the step decided the fight (<see cref="Fight.Outcome"/>).</param>
    /// <param name="signature">What the hull's signature system does; null for a hull without one.</param>
    public static IReadOnlyList<FightCue> Ship(Ship before, Ship after, bool decided, SignatureKind? signature = null)
    {
        var position = after.Motion.Position;
        var burns = after.Afterburner.On && !decided;
        var cues = new List<FightCue>(Held(before.Afterburner.On, burns, position, CueKind.AfterburnerStart, CueKind.AfterburnerStop));
        if (decided)
        {
            return cues;
        }

        if (!before.Shield.On && after.Shield.On)
        {
            cues.Add(new FightCue(CueKind.ShieldUp, position, null));
        }

        // A new dash starts its burst afresh, so the burst left grows; a running one only shrinks.
        if (after.Dash.Burst > before.Dash.Burst)
        {
            cues.Add(new FightCue(CueKind.Dash, position, null));
        }

        cues.AddRange(SignatureCues(before.Signature, after.Signature, position, signature));
        return cues;
    }

    /// <summary>
    /// A start (the time it has left grows, as only a start makes it) of Overcharge, Ram or Reflect, and Overcharge's end
    /// (it ran and runs no more); Ram's end sounds through its hit, if any, and Reflect's window ends quietly.
    /// </summary>
    private static IEnumerable<FightCue> SignatureCues(Signature before, Signature after, Vec2 position, SignatureKind? signature)
    {
        if (after.Running > before.Running)
        {
            var start = signature switch
            {
                SignatureKind.Overcharge => CueKind.OverchargeStart,
                SignatureKind.Ram => CueKind.RamStart,
                SignatureKind.Reflect => CueKind.ReflectStart,
                _ => (CueKind?)null,
            };
            if (start is { } kind)
            {
                yield return new FightCue(kind, position, null);
            }
        }
        else if (signature == SignatureKind.Overcharge && before.IsRunning && !after.IsRunning)
        {
            yield return new FightCue(CueKind.OverchargeEnd, position, null);
        }
    }

    /// <summary>One cue for each target whose signal (<see cref="ITarget.WindUpFraction"/>) was off before the step and is on after it.</summary>
    /// <param name="before">The targets at the start of the step.</param>
    /// <param name="after">The same targets, in the same order, at its end.</param>
    public static IReadOnlyList<FightCue> WindUps(IReadOnlyList<ITarget> before, IReadOnlyList<ITarget> after)
    {
        var cues = new List<FightCue>();
        var count = Math.Min(before.Count, after.Count);
        for (var index = 0; index < count; index++)
        {
            if (before[index].WindUpFraction <= 0 && after[index].WindUpFraction > 0)
            {
                cues.Add(new FightCue(CueKind.WindUp, after[index].Position, index));
            }
        }

        return cues;
    }

    /// <summary>One cue, at the mender, for each link (<see cref="Mending.Links"/>) that is on after the step and was off before it.</summary>
    /// <param name="before">The targets at the start of the step.</param>
    /// <param name="after">The same targets, in the same order, at its end.</param>
    public static IReadOnlyList<FightCue> MendLinks(IReadOnlyList<ITarget> before, IReadOnlyList<ITarget> after)
    {
        var started = Mending.Links(after).Except(Mending.Links(before));
        return [.. started.Select(link => new FightCue(CueKind.MendStart, after[link.Mender].Position, link.Mender))];
    }

    /// <summary>One cue, with the sound its data names, for each target whose cloak came on or went off in the step; none for one that broke up.</summary>
    /// <param name="before">The targets at the start of the step.</param>
    /// <param name="after">The same targets, in the same order, at its end.</param>
    public static IReadOnlyList<FightCue> Cloaks(IReadOnlyList<ITarget> before, IReadOnlyList<ITarget> after)
    {
        var cues = new List<FightCue>();
        for (var index = 0; index < Math.Min(before.Count, after.Count); index++)
        {
            var isOn = after[index].IsCloaked;
            if (before[index].IsCloaked != isOn && after[index] is Enemy { IsBroken: false, Kind.Cloak: { } cloak } enemy)
            {
                cues.Add(new FightCue(isOn ? CueKind.CloakOn : CueKind.CloakOff, enemy.Position, index, isOn ? cloak.Sound : cloak.OffSound));
            }
        }

        return cues;
    }

    /// <summary>
    /// A cue at the spot for each target that marked one in the step, and for each that jumped one where it left and one where
    /// it landed; the mark and the landing with the sounds its data names.
    /// </summary>
    /// <param name="before">The targets at the start of the step.</param>
    /// <param name="after">The same targets, in the same order, at its end.</param>
    public static IReadOnlyList<FightCue> Teleports(IReadOnlyList<ITarget> before, IReadOnlyList<ITarget> after)
    {
        var cues = new List<FightCue>();
        for (var index = 0; index < Math.Min(before.Count, after.Count); index++)
        {
            if (before[index] is not Enemy from || after[index] is not Enemy to)
            {
                continue;
            }

            if (to.Mark is { } mark && to.Phase.Jump.Spot != from.Phase.Jump.Spot)
            {
                cues.Add(new FightCue(CueKind.TeleportMark, mark.Shape.Center, index, to.CurrentPhase.Teleport?.Sound));
            }

            if (from.Phase.Jump.Spot is { } spot && to.Phase.Jump.Landed)
            {
                cues.Add(new FightCue(CueKind.TeleportOut, from.Position, index));
                cues.Add(new FightCue(CueKind.TeleportIn, spot, index, from.CurrentPhase.Teleport?.JumpSound));
            }
        }

        return cues;
    }

    /// <summary>A start cue for something of the ship that is on now and was off before, a stop cue for the other way round.</summary>
    private static IReadOnlyList<FightCue> Held(bool onBefore, bool onNow, Vec2 ship, CueKind start, CueKind stop)
    {
        if (onBefore == onNow)
        {
            return [];
        }

        return [new FightCue(onNow ? start : stop, ship, null)];
    }
}

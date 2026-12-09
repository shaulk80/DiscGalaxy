namespace DiscGalaxy.Core;

/// <summary>
/// Finds the cues of a fight step (<see cref="FightCue"/>) that come from comparing the fight before and after it:
/// a beam or an afterburner that began or stopped burning, a shield that came up, a dash that started, and a target
/// whose signal began. The bursts come from the guns themselves (<see cref="HostileFireResolved.Bursts"/>).
/// </summary>
public static class FightCues
{
    /// <summary>A start when the beam burns now and did not before, a stop when it burned before and does not now; otherwise none.</summary>
    /// <param name="ship">Where the ship is now.</param>
    public static IReadOnlyList<FightCue> Beam(bool burnedBefore, bool burnsNow, Vec2 ship)
    {
        return Held(burnedBefore, burnsNow, ship, CueKind.BeamStart, CueKind.BeamStop);
    }

    /// <summary>
    /// The ship's own cues: the afterburner's start and stop, the shield coming up, a dash starting. A decided fight
    /// steps no more, so an afterburner that burns in the deciding step stops with it, and nothing new starts.
    /// </summary>
    /// <param name="before">The ship at the start of the step.</param>
    /// <param name="after">The ship at its end.</param>
    /// <param name="decided">True when the step decided the fight (<see cref="Fight.Outcome"/>).</param>
    public static IReadOnlyList<FightCue> Ship(Ship before, Ship after, bool decided)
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

        return cues;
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

namespace DiscGalaxy.Core;

/// <summary>
/// Finds the cues of a fight step (<see cref="FightCue"/>) that come from comparing the fight before and after it:
/// a beam that began or stopped burning, and a target whose signal began. The bursts come from the guns themselves
/// (<see cref="HostileFireResolved.Bursts"/>).
/// </summary>
public static class FightCues
{
    /// <summary>A start when the beam burns now and did not before, a stop when it burned before and does not now; otherwise none.</summary>
    /// <param name="ship">Where the ship is now.</param>
    public static IReadOnlyList<FightCue> Beam(bool burnedBefore, bool burnsNow, Vec2 ship)
    {
        if (burnedBefore == burnsNow)
        {
            return [];
        }

        return [new FightCue(burnsNow ? CueKind.BeamStart : CueKind.BeamStop, ship, null)];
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
}

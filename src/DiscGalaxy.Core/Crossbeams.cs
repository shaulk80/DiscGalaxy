namespace DiscGalaxy.Core;

/// <summary>
/// Who holds a beam with whom (<see cref="SidesPart"/>, <see cref="CrossbeamPart"/>, decision 0057). Each enemy notes its
/// partner in its phase (<see cref="PhaseState.Partner"/>). Both work it out from the same list of targets
/// (<see cref="Surroundings.Targets"/>), so they agree, and their phases, which look only at that list and at their time, stay in step.
/// </summary>
public static class Crossbeams
{
    /// <summary>The beams that warn or burn, in the order of the first enemy of each pair.</summary>
    public static IReadOnlyList<Crossbeam> Of(IReadOnlyList<ITarget> targets, ArenaLayout arena)
    {
        var beams = new List<Crossbeam>();
        for (var index = 0; index < targets.Count; index++)
        {
            if (targets[index] is not Enemy { IsBroken: false, Phase.Partner: { } partner } first || partner <= index)
            {
                continue;
            }

            if (first.CurrentPhase.Crossbeam is { } part && targets[partner] is Enemy { IsBroken: false } second && second.CurrentPhase.Crossbeam is not null)
            {
                var line = new Segment(first.Position, second.Position);
                var warning = Math.Min(part.Warned(first.Phase), part.Warned(second.Phase));
                beams.Add(new Crossbeam(index, partner, line, warning, part, Cover(line, arena)));
            }
        }

        return beams;
    }

    /// <summary>
    /// The index of the enemy's partner: the one it has, while that one still flies with it, or else, for one without,
    /// the next one of its kind without a partner; those without pair up in the order of the fight. Null when there is none.
    /// </summary>
    internal static int? PartnerOf(Enemy enemy, Surroundings around)
    {
        if (enemy.Phase.Partner is { } current)
        {
            return IsPairing(around.Targets[current], enemy.Kind) ? current : null;
        }

        var free = new List<int>();
        for (var index = 0; index < around.Targets.Count; index++)
        {
            if (IsPairing(around.Targets[index], enemy.Kind) && around.Targets[index] is Enemy { Phase.Partner: null })
            {
                free.Add(index);
            }
        }

        var place = free.IndexOf(around.Self);
        var mate = place % 2 == 0 ? place + 1 : place - 1;
        return place >= 0 && mate < free.Count ? free[mate] : null;
    }

    /// <summary>True for an unbroken enemy of the kind in a phase flown in pairs.</summary>
    private static bool IsPairing(ITarget target, EnemyKind kind)
    {
        return target is Enemy { IsBroken: false } enemy && enemy.Kind.Id == kind.Id && enemy.CurrentPhase.FliesInPairs;
    }

    /// <summary>From the first asteroid's edge on the line to the last one's far edge; null when none lies on it.</summary>
    private static Segment? Cover(Segment line, ArenaLayout arena)
    {
        var back = new Segment(line.To, line.From);
        if (FirstRock(line, arena) is not { } near || FirstRock(back, arena) is not { } far)
        {
            return null;
        }

        return new Segment(near, far);
    }

    private static Vec2? FirstRock(Segment line, ArenaLayout arena)
    {
        var first = arena.Asteroids.Select(asteroid => line.EntersAt(asteroid.Shape)).Min();
        return first is { } fraction ? line.PointAt(fraction) : null;
    }
}

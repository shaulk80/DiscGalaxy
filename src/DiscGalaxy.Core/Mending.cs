namespace DiscGalaxy.Core;

/// <summary>
/// Who mends whom (<see cref="MendPart"/>, decision 0048). A mender notes its patient in its phase
/// (<see cref="PhaseState.Patient"/>); every target reads the same list (<see cref="Surroundings.Targets"/>), so the patient
/// sees the link and restores its own hull (<see cref="Restored"/>). An enemy has one mender at a time, and one that mends
/// or is mended does not take the other part too, so a pair never mends each other and one of them always fights on.
/// </summary>
public static class Mending
{
    /// <summary>The links that are on, in the order of their menders.</summary>
    public static IReadOnlyList<MendLink> Links(IReadOnlyList<ITarget> targets)
    {
        var links = new List<MendLink>();
        for (var index = 0; index < targets.Count; index++)
        {
            if (targets[index] is Enemy { Phase.Patient: { } patient } mender && Linked(mender, targets))
            {
                links.Add(new MendLink(index, patient));
            }
        }

        return links;
    }

    /// <summary>True while the mender's link is on: it has a patient that is not broken, within its range, and went its delay without a hit.</summary>
    internal static bool Linked(Enemy mender, IReadOnlyList<ITarget> targets)
    {
        if (mender.IsBroken || mender.CurrentPhase.Mend is not { } mend || mender.Phase.Patient is not { } index)
        {
            return false;
        }

        var patient = targets[index];
        return !patient.IsBroken && mender.Repair.Calm >= mend.Delay && (patient.Position - mender.Position).Length <= mend.Range;
    }

    /// <summary>
    /// The index of the enemy to mend: the one it mends already, or else the one of its kinds with the most hull to restore,
    /// more than its own; null when there is none. When two menders pick each other or the same enemy in one step, the first in the fight keeps it.
    /// </summary>
    internal static int? PatientOf(Enemy mender, MendPart mend, Surroundings around)
    {
        if (mender.Phase.Patient is { } current)
        {
            return !around.Targets[current].IsBroken && IsFree(current, around, true) ? current : null;
        }

        int? most = null;
        var restorable = mender.Restorable;
        for (var index = 0; index < around.Targets.Count; index++)
        {
            if (index != around.Self
                && around.Targets[index] is Enemy other
                && mend.Kinds.Contains(other.Kind.Id)
                && other.Restorable > restorable
                && IsFree(index, around, false))
            {
                most = index;
                restorable = other.Restorable;
            }
        }

        return most;
    }

    /// <summary>The enemy after one step of the links on it: each restores hull up to what its damage left (<see cref="Enemy.Restorable"/>).</summary>
    internal static Enemy Restored(Enemy enemy, Surroundings around, double deltaSeconds)
    {
        var restored = 0.0;
        foreach (var target in around.Targets)
        {
            if (target is Enemy mender && mender.Phase.Patient == around.Self && Linked(mender, around.Targets))
            {
                restored += mender.CurrentPhase.Mend!.PerSecond * deltaSeconds;
            }
        }

        return restored > 0 ? enemy with { Hull = enemy.Hull + Math.Min(restored, enemy.Restorable) } : enemy;
    }

    /// <summary>True when no other mender stands in the way of the moving enemy mending the patient.</summary>
    /// <param name="mends">The moving enemy mends that patient already, so only a mender before it in the fight takes it away.</param>
    private static bool IsFree(int patient, Surroundings around, bool mends)
    {
        for (var index = 0; index < around.Targets.Count; index++)
        {
            if (index == around.Self || (mends && index > around.Self) || around.Targets[index] is not Enemy { IsBroken: false, Phase.Patient: { } other })
            {
                continue;
            }

            if (other == patient || other == around.Self || index == patient)
            {
                return false;
            }
        }

        return true;
    }
}

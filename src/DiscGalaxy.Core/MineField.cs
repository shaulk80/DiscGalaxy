namespace DiscGalaxy.Core;

/// <summary>
/// The ship's mines for one step (decision 0038): each ages; an armed mine blows up when a target that is not broken
/// reaches into its trigger radius (<see cref="Mine.IsTriggeredBy"/>), and any mine blows up where it lies when its
/// time runs out. A blast is a missile's (<see cref="Blasting"/>): it never hurts the player's ship. Mines blow up in
/// the order they were laid, so a target one blast broke sets off no later mine. A target's spinning branch
/// (<see cref="BranchScreen"/>) that touches a mine destroys it without a blast, and a target behind one does not set a mine off.
/// </summary>
public static class MineField
{
    /// <param name="branches">The targets' branches, thrown and held; null for none.</param>
    public static MinesResolved Step(IReadOnlyList<Mine> mines, IReadOnlyList<ITarget> targets, double deltaSeconds, IReadOnlyList<BranchScreen>? branches = null)
    {
        var struck = targets.ToArray();
        var lying = new List<Mine>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        var screens = branches ?? [];
        foreach (var laid in mines)
        {
            var mine = laid with { Age = laid.Age + deltaSeconds };
            if (screens.Any(branch => branch.Contains(mine.Position)))
            {
                hits.Add(new ShotHit(mine.Position, HitTarget.Branch, null, false, WeaponKind.Mine, mine.Weapon.Damage));
            }
            else if (mine.IsSpent || (mine.IsArmed && struck.Any(target => SetsOff(target, mine, screens))))
            {
                blasts.Add(Blasting.Explode(struck, mine.Position, mine.Weapon.Damage, mine.Weapon.BlastRadius, WeaponKind.Mine, hits));
            }
            else
            {
                lying.Add(mine);
            }
        }

        return new MinesResolved(lying, struck, hits, blasts);
    }

    /// <summary>True when the target is near enough to set the mine off and no branch is between them.</summary>
    private static bool SetsOff(ITarget target, Mine mine, IReadOnlyList<BranchScreen> branches)
    {
        return mine.IsTriggeredBy(target) && !branches.Any(branch => branch.Parts(mine.Position, target.NearestPoint(mine.Position)));
    }

    /// <summary>How many of the mines the slot laid are out.</summary>
    public static int Out(IReadOnlyList<Mine> mines, int slot)
    {
        return mines.Count(mine => mine.Slot == slot);
    }
}

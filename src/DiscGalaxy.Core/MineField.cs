namespace DiscGalaxy.Core;

/// <summary>
/// The ship's mines for one step (decision 0038): each ages; an armed mine blows up when a target that is not broken
/// reaches into its trigger radius (<see cref="Mine.IsTriggeredBy"/>), and any mine blows up where it lies when its
/// time runs out. A blast is a missile's (<see cref="Blasting"/>): it never hurts the player's ship. Mines blow up in
/// the order they were laid, so a target one blast broke sets off no later mine.
/// </summary>
public static class MineField
{
    public static MinesResolved Step(IReadOnlyList<Mine> mines, IReadOnlyList<ITarget> targets, double deltaSeconds)
    {
        var struck = targets.ToArray();
        var lying = new List<Mine>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        foreach (var laid in mines)
        {
            var mine = laid with { Age = laid.Age + deltaSeconds };
            if (mine.IsSpent || (mine.IsArmed && struck.Any(mine.IsTriggeredBy)))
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

    /// <summary>How many of the mines the slot laid are out.</summary>
    public static int Out(IReadOnlyList<Mine> mines, int slot)
    {
        return mines.Count(mine => mine.Slot == slot);
    }
}

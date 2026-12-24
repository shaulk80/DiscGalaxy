namespace DiscGalaxy.Core;

/// <summary>
/// Moves blast missiles for one step: each turns toward its target (<see cref="Missile.Steered"/>), then flies on and
/// explodes (<see cref="Blasting"/>) where it first touches something or where its time runs out
/// (<see cref="WarheadFlight"/>).
/// </summary>
public static class MissileFlight
{
    /// <param name="branches">The targets' branches, thrown and held; null for none.</param>
    public static MissilesResolved Step(IReadOnlyList<Missile> missiles, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds, IReadOnlyList<BranchScreen>? branches = null)
    {
        var struck = targets.ToArray();
        var flying = new List<Missile>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        foreach (var launched in missiles)
        {
            var missile = launched.Steered(struck, deltaSeconds);
            var move = WarheadFlight.Advance(missile.Position, missile.Velocity, missile.SecondsLeft, struck, arena, deltaSeconds, branches);
            if (move.Stopped)
            {
                hits.Add(new ShotHit(move.Position, HitTarget.Branch, null, false, WeaponKind.Missile, missile.Weapon.Damage));
            }
            else if (move.Explodes)
            {
                blasts.Add(Blasting.Explode(struck, move.Position, missile.Weapon.Damage, missile.Weapon.BlastRadius, WeaponKind.Missile, hits));
            }
            else
            {
                flying.Add(missile with { Position = move.Position, SecondsLeft = missile.SecondsLeft - deltaSeconds });
            }
        }

        return new MissilesResolved(flying, struck, hits, blasts);
    }
}

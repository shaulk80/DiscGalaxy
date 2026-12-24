namespace DiscGalaxy.Core;

/// <summary>
/// Moves the ship's shells for one step (decision 0040). An armed shell whose slot the pilot detonates
/// (<see cref="Volley.Detonated"/>) explodes where it was at the start of the step, which is where the pilot saw it;
/// any other flies on and explodes where it first touches something or where its time runs out
/// (<see cref="WarheadFlight"/>), armed or not. The blast is a missile's (<see cref="Blasting"/>).
/// </summary>
public static class ShellFlight
{
    /// <param name="detonated">The weapon slots whose shells the pilot detonates in this step.</param>
    /// <param name="branches">The targets' branches, thrown and held; null for none.</param>
    public static ShellsResolved Step(IReadOnlyList<Shell> shells, IReadOnlyList<ITarget> targets, ArenaLayout arena, IReadOnlyList<int> detonated, double deltaSeconds, IReadOnlyList<BranchScreen>? branches = null)
    {
        var struck = targets.ToArray();
        var flying = new List<Shell>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        foreach (var shell in shells)
        {
            var move = shell.IsArmed && detonated.Contains(shell.Slot)
                ? new WarheadMove(shell.Position, true)
                : WarheadFlight.Advance(shell.Position, shell.Velocity, shell.SecondsLeft, struck, arena, deltaSeconds, branches);
            if (move.Stopped)
            {
                hits.Add(new ShotHit(move.Position, HitTarget.Branch, null, false, WeaponKind.Shell, shell.Weapon.Damage));
            }
            else if (move.Explodes)
            {
                blasts.Add(Blasting.Explode(struck, move.Position, shell.Weapon.Damage, shell.Weapon.BlastRadius, WeaponKind.Shell, hits));
            }
            else
            {
                flying.Add(shell with { Position = move.Position, Age = shell.Age + deltaSeconds });
            }
        }

        return new ShellsResolved(flying, struck, hits, blasts);
    }

    /// <summary>True while a shell the slot fired is in flight: the slot fires no other, and a press detonates it.</summary>
    public static bool IsOut(IReadOnlyList<Shell> shells, int slot)
    {
        return shells.Any(shell => shell.Slot == slot);
    }
}

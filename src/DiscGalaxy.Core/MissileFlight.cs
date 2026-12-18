namespace DiscGalaxy.Core;

/// <summary>
/// Moves blast missiles for one step: each turns toward its target (<see cref="Missile.Steered"/>), then flies on and
/// explodes (<see cref="Blasting"/>) where it first touches something or where its time runs out
/// (<see cref="WarheadFlight"/>).
/// </summary>
public static class MissileFlight
{
    public static MissilesResolved Step(IReadOnlyList<Missile> missiles, IReadOnlyList<ITarget> targets, ArenaLayout arena, double deltaSeconds)
    {
        var struck = targets.ToArray();
        var flying = new List<Missile>();
        var hits = new List<ShotHit>();
        var blasts = new List<Blast>();
        foreach (var launched in missiles)
        {
            var missile = launched.Steered(struck, deltaSeconds);
            var move = WarheadFlight.Advance(missile.Position, missile.Velocity, missile.SecondsLeft, struck, arena, deltaSeconds);
            if (move.Explodes)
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

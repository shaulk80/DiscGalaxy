namespace DiscGalaxy.Core;

/// <summary>
/// A blast, shared by blast missiles (<see cref="MissileFlight"/>), shells (<see cref="ShellFlight"/>) and mines (<see cref="MineField"/>): it takes its
/// damage from every target that is not yet broken and whose hull reaches into its radius, except a target whose shield
/// covers the hull point nearest the blast (<see cref="ITarget.Guards"/>). It never hurts the player's ship (decision
/// 0007).
/// </summary>
public static class Blasting
{
    /// <param name="targets">The targets, changed in place.</param>
    /// <param name="weapon">What exploded, for the hits: <see cref="WeaponKind.Missile"/>, <see cref="WeaponKind.Shell"/> or <see cref="WeaponKind.Mine"/>.</param>
    /// <param name="hits">Gets one hit for every target the blast reaches, on its shield when that covers the blast.</param>
    public static Blast Explode(ITarget[] targets, Vec2 center, double damage, double radius, WeaponKind weapon, List<ShotHit> hits)
    {
        for (var index = 0; index < targets.Length; index++)
        {
            var target = targets[index];
            var edge = target.NearestPoint(center);
            if (target.IsBroken || (edge - center).Length > radius)
            {
                continue;
            }

            var shielded = target.Guards(center);
            targets[index] = shielded ? target : target.Damaged(damage);
            hits.Add(new ShotHit(edge, shielded ? HitTarget.Shield : HitTarget.Target, index, targets[index].IsBroken, weapon, damage));
        }

        return new Blast(center, radius);
    }
}

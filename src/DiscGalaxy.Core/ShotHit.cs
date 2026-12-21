namespace DiscGalaxy.Core;

/// <summary>A round, beam or missile blast that hit something in the last step, for the game to show (a flash, a spark, a break-up).</summary>
/// <param name="Position">Where the shot met the surface; for a blast, the target's edge nearest the blast.</param>
/// <param name="TargetIndex">For a target or its shield, its index in <see cref="Fight.Targets"/>; otherwise null.</param>
/// <param name="BrokeTarget">True when this hit took the target's, or the hostile missile's, last hull points.</param>
/// <param name="Weapon">What hit: <see cref="WeaponKind.Cannon"/> for every round, the targets' included.</param>
/// <param name="Damage">The damage the shot carried, whether or not what it hit took it; a beam's is the step's share.</param>
public readonly record struct ShotHit(Vec2 Position, HitTarget Target, int? TargetIndex, bool BrokeTarget, WeaponKind Weapon, double Damage)
{
    /// <summary>True for a pulse beam's hit, which sounds and throws sparks as a round's; a held beam's step does neither (decision 0037).</summary>
    public bool Pulse { get; init; }

    /// <summary>A held beam's share of a step: it sounds through the beam's loop and throws no sparks.</summary>
    public bool IsBurn => Weapon == WeaponKind.Beam && !Pulse;
}

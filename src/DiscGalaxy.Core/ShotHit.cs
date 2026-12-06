namespace DiscGalaxy.Core;

/// <summary>A round, beam or missile blast that hit something in the last step, for the game to show (a flash, a spark, a break-up).</summary>
/// <param name="Position">Where the shot met the surface; for a blast, the target's edge nearest the blast.</param>
/// <param name="TargetIndex">For a target or its shield, its index in <see cref="Fight.Targets"/>; otherwise null.</param>
/// <param name="BrokeTarget">True when this hit took the target's last hull points.</param>
public readonly record struct ShotHit(Vec2 Position, HitTarget Target, int? TargetIndex, bool BrokeTarget);

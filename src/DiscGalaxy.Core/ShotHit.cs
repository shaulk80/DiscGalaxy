namespace DiscGalaxy.Core;

/// <summary>A round, beam or missile blast that hit something in the last step, for the game to show (a flash, a spark, a break-up).</summary>
/// <param name="Position">Where the shot met the surface; for a blast, the drone's edge nearest the blast.</param>
/// <param name="DroneIndex">For a drone, its index in <see cref="Fight.Drones"/>; otherwise null.</param>
/// <param name="BrokeDrone">True when this hit took the drone's last hull points.</param>
public readonly record struct ShotHit(Vec2 Position, HitTarget Target, int? DroneIndex, bool BrokeDrone);

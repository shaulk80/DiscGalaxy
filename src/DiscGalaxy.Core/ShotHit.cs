namespace DiscGalaxy.Core;

/// <summary>A round that hit something in the last step, for the game to show (a flash, a spark, a break-up).</summary>
/// <param name="Position">Where the round met the surface.</param>
/// <param name="DroneIndex">For a drone, its index in <see cref="Fight.Drones"/>; otherwise null.</param>
/// <param name="BrokeDrone">True when this hit took the drone's last hull points.</param>
public readonly record struct ShotHit(Vec2 Position, HitTarget Target, int? DroneIndex, bool BrokeDrone);

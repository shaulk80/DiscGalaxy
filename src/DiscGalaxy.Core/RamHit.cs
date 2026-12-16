namespace DiscGalaxy.Core;

/// <summary>The ramming ship met a target in the last step (<see cref="Ramming"/>), for the game to show and sound.</summary>
/// <param name="Position">The point of the target's hull nearest the ship's center, where they met.</param>
/// <param name="TargetIndex">The target's index in <see cref="Fight.Targets"/>.</param>
/// <param name="Shielded">True when the target's shield covered that point, so it took no damage.</param>
/// <param name="BrokeTarget">True when the ram took the target's last hull points.</param>
/// <param name="Damage">The damage the ram carried, whether or not the target took it.</param>
public readonly record struct RamHit(Vec2 Position, int TargetIndex, bool Shielded, bool BrokeTarget, double Damage);

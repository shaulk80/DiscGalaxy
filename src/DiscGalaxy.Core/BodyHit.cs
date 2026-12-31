namespace DiscGalaxy.Core;

/// <summary>A target met something solid in the last step, for the game to show and sound: the ramming ship (<see cref="Ramming"/>) or the planet (<see cref="FightStep.Crashes"/>).</summary>
/// <param name="Position">Where they met: the point of the target's hull nearest the ship's center, or the one on the planet's surface.</param>
/// <param name="TargetIndex">The target's index in <see cref="Fight.Targets"/>.</param>
/// <param name="Shielded">True when the target's shield covered that point, so it took no damage.</param>
/// <param name="BrokeTarget">True when it took the target's last hull points.</param>
/// <param name="Damage">The damage it carried, whether or not the target took it.</param>
public readonly record struct BodyHit(Vec2 Position, int TargetIndex, bool Shielded, bool BrokeTarget, double Damage);

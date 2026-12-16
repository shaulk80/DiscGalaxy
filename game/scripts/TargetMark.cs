using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>Where a shot or a ram met a target, for <see cref="HitEffects"/> to show.</summary>
/// <param name="Position">Where it met the hull, the shield, an asteroid or the wall.</param>
/// <param name="Index">The target's index in the fight; null for an asteroid or the wall.</param>
/// <param name="Target">The target after the hit; null for an asteroid or the wall.</param>
/// <param name="Shielded">True when the target's shield took it.</param>
/// <param name="Broke">True when it took the target's last hull points.</param>
public readonly record struct TargetMark(Vec2 Position, int? Index, ITarget? Target, bool Shielded, bool Broke);

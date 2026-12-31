namespace DiscGalaxy.Core;

/// <summary>A target flew, or was pushed, into the planet (<see cref="PlanetLanding"/>, decision 0071).</summary>
/// <param name="Position">Where on the surface it met the planet.</param>
/// <param name="Shielded">True when the target's shield covered the part of the hull that touched, so it took no damage.</param>
/// <param name="Damage">What the impact does, whether or not the target took it.</param>
public readonly record struct TargetImpact(Vec2 Position, bool Shielded, double Damage);

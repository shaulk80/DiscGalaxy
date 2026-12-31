namespace DiscGalaxy.Core;

/// <summary>A hull flew into the planet fast enough to be hurt (<see cref="PlanetLanding"/>).</summary>
/// <param name="Position">Where on the surface it met the planet.</param>
/// <param name="Damage">Hull points it costs, before any shield.</param>
internal readonly record struct PlanetImpact(Vec2 Position, double Damage);

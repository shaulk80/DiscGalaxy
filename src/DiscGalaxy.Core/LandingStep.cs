namespace DiscGalaxy.Core;

/// <summary>The ship clear of the arena's obstacles (<see cref="PlanetLanding"/>), and the hit it took by flying into the planet, or null.</summary>
public readonly record struct LandingStep(Ship Ship, ShipHit? Hit);

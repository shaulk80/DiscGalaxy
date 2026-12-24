namespace DiscGalaxy.Core;

/// <summary>A hostile round or missile met the ship's reflecting shield in the last step and flies back (<see cref="HostileFire"/>, decision 0035; <see cref="HostileMissileFlight"/>, decision 0047); or a thrown branch met it and turned home, or passed it on its way back (<see cref="HostileBranchFlight"/>, decision 0058).</summary>
/// <param name="Position">Where it met the shield's ring.</param>
/// <param name="Shooter">The index in <see cref="Fight.Targets"/> of the target it flies back at; null when unknown.</param>
/// <param name="Damage">The damage it carries back (<see cref="ReflectParameters.DamageFactor"/>).</param>
public readonly record struct RoundReflected(Vec2 Position, int? Shooter, double Damage);

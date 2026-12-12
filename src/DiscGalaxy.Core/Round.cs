namespace DiscGalaxy.Core;

/// <summary>A cannon round in flight: it flies straight until it hits something or its time runs out.</summary>
/// <param name="SecondsLeft">Time until it is gone (<see cref="CannonParameters.RoundSeconds"/> when fired).</param>
/// <param name="Damage">Hull points it takes from a drone it hits.</param>
/// <param name="Source">For a hostile round, whose gun fired it (<see cref="HostileFire.Step"/>); null for the player's rounds.</param>
public readonly record struct Round(Vec2 Position, Vec2 Velocity, double SecondsLeft, double Damage, DamageSource? Source = null);

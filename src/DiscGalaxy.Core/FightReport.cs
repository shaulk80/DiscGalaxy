namespace DiscGalaxy.Core;

/// <summary>What the result screen shows after a fight (<see cref="Fight.Report"/>).</summary>
/// <param name="Seconds">How long the fight ran, the tactical pause left out.</param>
/// <param name="Kills">The targets broken.</param>
/// <param name="Targets">The targets the fight brought.</param>
/// <param name="Damage">The damage the ship took by source, the most first.</param>
/// <param name="KillingBlow">On a loss, the source of the hit that destroyed the ship; otherwise null.</param>
public sealed record FightReport(FightOutcome Outcome, double Seconds, int Kills, int Targets, IReadOnlyList<DamageEntry> Damage, DamageSource? KillingBlow);

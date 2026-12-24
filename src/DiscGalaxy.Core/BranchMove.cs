namespace DiscGalaxy.Core;

/// <summary>A thrown branch after one step of its flight (<see cref="HostileBranch.Flown"/>).</summary>
/// <param name="IsBack">Its thrower has it again.</param>
/// <param name="Bounce">Where it met an asteroid or the wall, which turned it back in this step; null when nothing did.</param>
public readonly record struct BranchMove(HostileBranch Branch, bool IsBack = false, ShotHit? Bounce = null);

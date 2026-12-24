namespace DiscGalaxy.Core;

/// <summary>Where along its path a round or a beam meets something first (<see cref="ShotImpacts.First"/>).</summary>
/// <param name="Fraction">0 at the start of the path, 1 at its end.</param>
/// <param name="TargetIndex">For a target or its shield, its index; otherwise null.</param>
/// <param name="Branch">For <see cref="HitTarget.Branch"/>, the branch; otherwise null.</param>
public readonly record struct ShotImpact(double Fraction, HitTarget Target, int? TargetIndex, BranchScreen? Branch = null);

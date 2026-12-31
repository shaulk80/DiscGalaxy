namespace DiscGalaxy.Core;

/// <summary>A target after one step of its own motion (<see cref="ITarget.Flown"/>).</summary>
/// <param name="Impact">Its impact on the planet in the step, fast enough to hurt; null for none.</param>
public readonly record struct TargetFlight(ITarget Target, TargetImpact? Impact = null);

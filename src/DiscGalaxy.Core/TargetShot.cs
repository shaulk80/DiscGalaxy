namespace DiscGalaxy.Core;

/// <summary>A target after one step of its gun (<see cref="ITarget.Aimed"/>) and the round it fired in it, if any.</summary>
public sealed record TargetShot(ITarget Target, Round? Round);

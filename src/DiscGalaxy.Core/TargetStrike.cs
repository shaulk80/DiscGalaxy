namespace DiscGalaxy.Core;

/// <summary>A target after it was asked to strike the ship (<see cref="ITarget.Strike"/>), and its hit, or null when it did not strike.</summary>
public sealed record TargetStrike(ITarget Target, StrikeHit? Hit);

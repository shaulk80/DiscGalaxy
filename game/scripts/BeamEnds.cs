namespace DiscGalaxy.Game;

/// <summary>How a stretch of beam looks at each end (<see cref="BeamArt"/>), so it can narrow and fade along its length.</summary>
/// <param name="FromGlow">Width of the soft glow at the start, as a share of its full width.</param>
/// <param name="ToGlow">The same at the end.</param>
/// <param name="FromStrength">Opacity at the start, 0 to 1.</param>
/// <param name="ToStrength">The same at the end.</param>
public readonly record struct BeamEnds(float FromGlow, float ToGlow, float FromStrength, float ToStrength);

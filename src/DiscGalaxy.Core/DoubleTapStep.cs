namespace DiscGalaxy.Core;

/// <summary>The double-tap watch after one step (<see cref="DoubleTap.Step"/>) and the side tapped twice in it: -1, 1, or 0 for none.</summary>
public readonly record struct DoubleTapStep(DoubleTap Taps, int Side);

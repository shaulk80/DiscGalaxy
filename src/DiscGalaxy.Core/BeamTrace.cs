namespace DiscGalaxy.Core;

/// <summary>A beam as it burned in a step (<see cref="BeamStrike"/>), for drawing.</summary>
/// <param name="Ray">From the gun pod to where the beam stopped, or to the end of its range.</param>
/// <param name="Stopped">True when something stopped it (a target, its shield, an asteroid or the wall), so it burns there.</param>
public readonly record struct BeamTrace(Segment Ray, bool Stopped);

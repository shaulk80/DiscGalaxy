namespace DiscGalaxy.Core;

/// <summary>A beam as it burned in a step (<see cref="BeamStrike"/>), for drawing.</summary>
/// <param name="Ray">From the gun pod to where the beam stopped, or to the end of its range; a wide beam's middle line.</param>
/// <param name="Stopped">
/// True when something stopped it, so it burns there: a target or its shield, an asteroid or the wall; a wide beam only
/// an asteroid or the wall, since it passes through targets.
/// </param>
/// <param name="Width">Pixels across a wide beam's strip; 0 for a ray.</param>
/// <param name="Pulse">True for a pulse, which the game shows fading after its step.</param>
public readonly record struct BeamTrace(Segment Ray, bool Stopped, double Width = 0, bool Pulse = false)
{
    /// <summary>Where a wide beam touched the targets in its strip, each burning there; empty for a ray, whose burn is its end.</summary>
    public IReadOnlyList<Vec2> Burns { get; init; } = [];
}

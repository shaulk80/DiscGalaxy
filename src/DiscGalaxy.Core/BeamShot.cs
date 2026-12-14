namespace DiscGalaxy.Core;

/// <summary>A beam fired in one step (<see cref="Gunnery.Fire"/>), before it meets anything (<see cref="BeamStrike"/>).</summary>
/// <param name="Ray">From its slot's gun pod along the slot's aim, as long as the beam's range.</param>
/// <param name="Damage">Hull points it takes in this step from the drone it touches.</param>
public readonly record struct BeamShot(Segment Ray, double Damage);

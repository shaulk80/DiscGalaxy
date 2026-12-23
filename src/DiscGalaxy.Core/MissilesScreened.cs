namespace DiscGalaxy.Core;

/// <summary>The fight's targets and the hostile missiles and mines after the ship's weapons (<see cref="MissileScreen.Split"/>).</summary>
/// <param name="Missiles">Those still in flight.</param>
/// <param name="Mines">Those still out.</param>
/// <param name="ShotDown">The missiles and mines the ship's weapons shot in the step; they do no damage.</param>
public sealed record MissilesScreened(IReadOnlyList<ITarget> Targets, IReadOnlyList<HostileMissile> Missiles, IReadOnlyList<HostileMine> Mines, IReadOnlyList<IHostileOrdnance> ShotDown);

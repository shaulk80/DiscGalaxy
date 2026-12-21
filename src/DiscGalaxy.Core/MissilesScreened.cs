namespace DiscGalaxy.Core;

/// <summary>The fight's targets and the hostile missiles after the ship's weapons (<see cref="MissileScreen.Split"/>).</summary>
/// <param name="Missiles">Those still in flight.</param>
/// <param name="ShotDown">Those the ship's weapons shot down in the step; they do no damage.</param>
public sealed record MissilesScreened(IReadOnlyList<ITarget> Targets, IReadOnlyList<HostileMissile> Missiles, IReadOnlyList<HostileMissile> ShotDown);

namespace DiscGalaxy.Core;

/// <summary>A link through which one enemy restores another's hull (<see cref="Mending"/>, decision 0048).</summary>
/// <param name="Mender">Index in <see cref="Fight.Targets"/> of the enemy that mends.</param>
/// <param name="Patient">Index of the enemy it mends.</param>
public readonly record struct MendLink(int Mender, int Patient);

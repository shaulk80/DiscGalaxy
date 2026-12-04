namespace DiscGalaxy.Core;

/// <summary>What firing did in one step (<see cref="Gunnery.Fire"/>): energy spent, reloads started, new rounds, beams fired.</summary>
public sealed record Volley(Ship Ship, IReadOnlyList<WeaponSlot> Slots, IReadOnlyList<Round> Rounds, IReadOnlyList<BeamShot> Beams);

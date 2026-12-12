namespace DiscGalaxy.Core;

/// <summary>A pickup the ship took in a fight step (<see cref="FightStep.Taken"/>), for its sound, its flash and the HUD bar it filled.</summary>
/// <param name="Index">The pickup's index in <see cref="Fight.Pickups"/>.</param>
/// <param name="Position">Where it lay.</param>
/// <param name="Gained">Energy or hull points the ship got from it.</param>
public readonly record struct PickupTaken(int Index, PickupKind Kind, Vec2 Position, double Gained);

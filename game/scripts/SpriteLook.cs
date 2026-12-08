namespace DiscGalaxy.Game;

/// <summary>The state a hull sprite shows (<see cref="HullSprite"/>).</summary>
/// <param name="Condition">The hull left, 0 to 1; burn marks show as it falls.</param>
/// <param name="Flashing">Just hit: the sprite flashes white-hot.</param>
/// <param name="Repairing">Repairing itself: the sprite pulses green.</param>
public sealed record SpriteLook(float Condition, bool Flashing, bool Repairing);

namespace DiscGalaxy.Game;

/// <summary>The state a hull sprite shows (<see cref="HullSprite"/>).</summary>
/// <param name="Condition">The hull left, 0 to 1; burn marks show as it falls.</param>
/// <param name="Flash">Just hit: how the sprite flashes.</param>
/// <param name="Repairing">Repairing itself: the sprite pulses green.</param>
public sealed record SpriteLook(float Condition, HullFlash Flash, bool Repairing);

using Godot;

namespace DiscGalaxy.Game;

/// <summary>What the arena wall is drawn for (<see cref="StylePainter.DrawWall"/>).</summary>
/// <param name="Radius">Pixels of the wall from the arena's center, the canvas origin.</param>
/// <param name="ViewCenter">The middle of the view.</param>
/// <param name="HalfSize">Pixels from the middle of the view to its farthest corner.</param>
/// <param name="Ship">The player's ship; the wall brightens where it is near.</param>
public sealed record WallView(float Radius, Vector2 ViewCenter, float HalfSize, Vector2 Ship);

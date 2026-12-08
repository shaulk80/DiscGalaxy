using Godot;

namespace DiscGalaxy.Game;

/// <summary>One piece of a broken hull (<see cref="ShardLayout"/>), in the hull's own frame, nose along +X.</summary>
/// <param name="Piece">Its outline, a part of the hull's.</param>
/// <param name="TextureCoordinates">Each corner's place on the hull's sprite (<see cref="SpriteFrame"/>).</param>
/// <param name="Center">The middle of its corners, which it turns around.</param>
/// <param name="Direction">Unit vector it flies along, away from where the hull broke.</param>
/// <param name="Speed">Pixels per second it flies at first.</param>
/// <param name="Spin">Radians per second it turns.</param>
public sealed record Shard(Vector2[] Piece, Vector2[] TextureCoordinates, Vector2 Center, Vector2 Direction, float Speed, float Spin);

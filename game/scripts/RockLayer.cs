using Godot;

namespace DiscGalaxy.Game;

/// <summary>One lighter layer of an asteroid in <see cref="RockArt"/>.</summary>
/// <param name="Size">Its size as a share of the outline.</param>
/// <param name="Shift">How far it moves toward the light, as a share of the radius.</param>
/// <param name="Color">Its color.</param>
public sealed record RockLayer(float Size, float Shift, Color Color);

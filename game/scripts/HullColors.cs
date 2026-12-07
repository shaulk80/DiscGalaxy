using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// The colors of one hull in the rich line art (<see cref="HullArt"/>). Values above 1 are brighter than white and
/// bloom with the 2D glow.
/// </summary>
/// <param name="Fill">The hull's body.</param>
/// <param name="Plate">The raised inner plate.</param>
/// <param name="Panel">The panel lines.</param>
/// <param name="Line">The outline.</param>
/// <param name="Canopy">The cockpit.</param>
/// <param name="Engine">The engine glow.</param>
public sealed record HullColors(Color Fill, Color Plate, Color Panel, Color Line, Color Canopy, Color Engine);

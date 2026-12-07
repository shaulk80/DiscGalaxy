using DiscGalaxy.Core;

namespace DiscGalaxy.Game;

/// <summary>One layer of stars in <see cref="StarBackdrop"/>.</summary>
/// <param name="Layout">Where its stars lie.</param>
/// <param name="Parallax">How far it appears to move compared to the arena: 0 stays on the screen, 1 is fixed in the arena.</param>
/// <param name="Size">Pixels of its largest stars' radius.</param>
public sealed record StarLayer(DustLayout Layout, float Parallax, float Size);

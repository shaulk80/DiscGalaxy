namespace DiscGalaxy.Core;

/// <summary>Where the hull overlaps a surface: how far to move the ship to just touch it, and the surface's normal.</summary>
/// <param name="Push">Moves the ship out of the overlap.</param>
/// <param name="Normal">Unit vector from the surface toward the free side.</param>
public readonly record struct HullContact(Vec2 Push, Vec2 Normal);

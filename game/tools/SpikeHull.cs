using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Tools;

/// <summary>Spike of M5: a hull the bake renders, with the parts its blockout marks.</summary>
/// <param name="Shape">The outline, nose along +X, as the collisions use it.</param>
/// <param name="Mounts">The gun pods, engine and thrusters to mark on the blockout; null for a hull without them.</param>
public sealed record SpikeHull(Polygon Shape, ShipMounts? Mounts);

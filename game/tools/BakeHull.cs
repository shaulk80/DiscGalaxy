using System.Collections.Generic;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Tools;

/// <summary>A hull the bake renders, with the parts its blockout marks.</summary>
/// <param name="Shape">The outline, nose along +X, as the collisions use it.</param>
/// <param name="Mounts">The engine and thrusters to mark on the blockout; null for a hull without them.</param>
/// <param name="Pods">The gun pods to mark on the blockout, one per slot; empty for a hull without them.</param>
public sealed record BakeHull(Polygon Shape, ShipMounts? Mounts, IReadOnlyList<HullPoint> Pods);

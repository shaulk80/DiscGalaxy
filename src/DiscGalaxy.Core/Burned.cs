namespace DiscGalaxy.Core;

/// <summary>The ship and the targets after a step in the star's heat (<see cref="Burning"/>).</summary>
/// <param name="Hit">What the heat did to the ship; null when no pulse reached it.</param>
/// <param name="Burns">The targets the heat reached, each where its hull is nearest to the star.</param>
public sealed record Burned(Ship Ship, ShipHit? Hit, IReadOnlyList<ITarget> Targets, IReadOnlyList<BodyHit> Burns);

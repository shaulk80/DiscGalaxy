using System.Collections.Generic;
using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Tools;

/// <summary>A hull to render from its blockout (<see cref="BakeSubjects"/>).</summary>
/// <param name="Id">A player hull's id in hulls.json, "drone" or "turret" for the practice drones, the id of a kind of debris in debris.json, otherwise an enemy's id in data/enemies; also the sprite's name.</param>
/// <param name="Seed">The render's seed, so a render can be repeated.</param>
/// <param name="Prompt">What the image model is asked to make of the blockout.</param>
/// <param name="Hull">
/// A candidate outline that is not in the game data yet, nose along +X; null for a hull from the data. A candidate's
/// sprite goes to the source folder (<see cref="ArtPaths.Candidate"/>), not to the game.
/// </param>
/// <param name="Mounts">A candidate's engine and thrusters, marked on its blockout; null for none.</param>
/// <param name="Pods">A candidate's gun pods, marked on its blockout; null for none.</param>
public sealed record HullSubject(string Id, long Seed, string Prompt, IReadOnlyList<HullPoint>? Hull = null, ShipMounts? Mounts = null, IReadOnlyList<HullPoint>? Pods = null)
{
    public bool IsCandidate => Hull is not null;
}

namespace DiscGalaxy.Game.Tools;

/// <summary>A hull to render from its blockout (<see cref="SpikeSubjects"/>).</summary>
/// <param name="Id">"ship" for the player's ship, otherwise an enemy's id in enemies.json; also the sprite's name.</param>
/// <param name="Seed">The render's seed, so a render can be repeated.</param>
/// <param name="Prompt">What the image model is asked to make of the blockout.</param>
public sealed record HullSubject(string Id, long Seed, string Prompt);

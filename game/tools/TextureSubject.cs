namespace DiscGalaxy.Game.Tools;

/// <summary>A seamless texture to render from a prompt alone (<see cref="SpikeSubjects"/>).</summary>
/// <param name="Id">The texture's name.</param>
/// <param name="Seed">The render's seed, so a render can be repeated.</param>
/// <param name="Size">Pixels of the square texture the game draws.</param>
/// <param name="Prompt">What the image model is asked to paint.</param>
public sealed record TextureSubject(string Id, long Seed, int Size, string Prompt);

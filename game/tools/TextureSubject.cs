namespace DiscGalaxy.Game.Tools;

/// <summary>A texture to render from a prompt alone (<see cref="BakeSubjects"/>).</summary>
/// <param name="Id">The texture's name.</param>
/// <param name="Seed">The render's seed, so a render can be repeated.</param>
/// <param name="Size">Pixels of the square texture the game draws.</param>
/// <param name="Prompt">What the image model is asked to paint.</param>
/// <param name="Seamless">True for a texture that repeats, whose edges are made to meet; false for one the game shows once, such as a planet's surface.</param>
/// <param name="Denoise">For a texture painted over a layout (<see cref="ArtPaths.Layout"/>), how far it may leave it, from 0 (not at all) to 1; null for one without a layout.</param>
public sealed record TextureSubject(string Id, long Seed, int Size, string Prompt, bool Seamless = true, double? Denoise = null);

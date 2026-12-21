namespace DiscGalaxy.Core;

/// <summary>One file of a data folder that holds a file per thing, such as game/data/art or game/data/enemies.</summary>
/// <param name="Name">The file's name with its extension, without its folder, such as "mortar.json"; error messages name it.</param>
/// <param name="Text">The file's whole text.</param>
public sealed record DataFile(string Name, string Text);

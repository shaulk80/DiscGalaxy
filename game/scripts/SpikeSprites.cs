using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Spike of M5: the rendered sprites and textures in res://art/spike, made by the sprite bake (game/tools/SpriteBake).
/// A hull's sprite is cut to its outline at the hull size of decision 0017 (<see cref="HullSize"/>). A missing file is
/// null, so the painter falls back to drawing that thing in code.
/// </summary>
public static class SpikeSprites
{
    public const string Folder = "res://art/spike";

    public const string ShipId = "ship";

    public const string RockId = "rock";

    public const string BackdropId = "backdrop";

    private static readonly Dictionary<string, Texture2D?> Loaded = [];

    /// <summary>The sprite of a hull ("ship" or an enemy's id) at a hull size, such as res://art/spike/ship-2x.png.</summary>
    public static string HullPath(string id, double size)
    {
        return $"{Folder}/{id}-{size.ToString("0.#", CultureInfo.InvariantCulture)}x.png";
    }

    public static string TexturePath(string id)
    {
        return $"{Folder}/{id}.png";
    }

    public static Texture2D? Hull(string id)
    {
        return Texture(HullPath(id, HullSize.Factor));
    }

    public static Texture2D? Texture(string path)
    {
        if (!Loaded.TryGetValue(path, out var texture))
        {
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Loaded[path] = texture;
        }

        return texture;
    }
}

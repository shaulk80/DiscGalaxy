using System;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>Reads the tuning data files under res://data and hands their text to the Core parser (decision 0004).</summary>
public static class DataFiles
{
    private const string ShipPath = "res://data/ship.json";

    private const string ArenaPath = "res://data/arena.json";

    private const string WeaponsPath = "res://data/weapons.json";

    public static Result<ShipParameters> LoadShip()
    {
        return Load(ShipPath, ShipParameters.Parse);
    }

    public static Result<ArenaLayout> LoadArena()
    {
        return Load(ArenaPath, ArenaLayout.Parse);
    }

    public static Result<WeaponCatalog> LoadWeapons()
    {
        return Load(WeaponsPath, WeaponCatalog.Parse);
    }

    private static Result<T> Load<T>(string path, Func<string, Result<T>> parse)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            return Result<T>.Fail($"Cannot open {path}: {Godot.FileAccess.GetOpenError()}");
        }

        return parse(file.GetAsText());
    }
}

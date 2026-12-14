using System;
using System.Collections.Generic;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Reads the tuning data files under res://data and hands their text to the Core parser (decision 0004).
/// </summary>
public static class DataFiles
{
    private const string HullsPath = "res://data/hulls.json";

    private const string ArenaPath = "res://data/arena.json";

    private const string WeaponsPath = "res://data/weapons.json";

    private const string EnemiesPath = "res://data/enemies.json";

    private const string FightsPath = "res://data/fights.json";

    private const string SoundsPath = "res://data/sounds.json";

    private const string MusicPath = "res://data/music.json";

    public static Result<HullCatalog> LoadHulls()
    {
        return Load(HullsPath, HullCatalog.Parse);
    }

    /// <summary>The hull a session starts with, the first in hulls.json; the checks and the sprite bake fly or draw it.</summary>
    public static Result<ShipParameters> LoadShip()
    {
        var hulls = LoadHulls();
        return hulls.Value is null ? Result<ShipParameters>.Fail(hulls.Error ?? "Hull data did not load.") : Result<ShipParameters>.Ok(hulls.Value.First);
    }

    public static Result<ArenaLayout> LoadArena()
    {
        return Load(ArenaPath, ArenaLayout.Parse);
    }

    public static Result<WeaponCatalog> LoadWeapons()
    {
        return Load(WeaponsPath, WeaponCatalog.Parse);
    }

    public static Result<EnemyCatalog> LoadEnemies()
    {
        return Load(EnemiesPath, EnemyCatalog.Parse);
    }

    public static Result<SoundCatalog> LoadSounds()
    {
        return Load(SoundsPath, SoundCatalog.Parse);
    }

    public static Result<MusicCatalog> LoadMusic()
    {
        return Load(MusicPath, MusicCatalog.Parse);
    }

    /// <summary>The fight list; its enemies are checked against the arena and the enemy data.</summary>
    public static Result<FightList> LoadFights(ArenaLayout arena, EnemyCatalog enemies)
    {
        return Load(FightsPath, json => FightList.Parse(json, arena, enemies));
    }

    /// <summary>Arena, enemy and fight data together, for the fight list and the fight; the first error wins.</summary>
    public static Result<FightList> LoadFightList()
    {
        return LoadWithFights((fights, _, _) => fights);
    }

    /// <summary>The fights by group with what each brings, for the session screen; the first error wins.</summary>
    public static Result<IReadOnlyList<FightGroupPreview>> LoadFightPreview()
    {
        return LoadWithFights((fights, arena, enemies) => fights.Preview(arena, enemies));
    }

    /// <summary>Reads arena, enemy and fight data, then makes what is asked from them; the first error wins.</summary>
    private static Result<T> LoadWithFights<T>(Func<FightList, ArenaLayout, EnemyCatalog, T> make)
    {
        var arena = LoadArena();
        var enemies = LoadEnemies();
        if (arena.Value is null || enemies.Value is null)
        {
            return Result<T>.Fail(arena.Error ?? enemies.Error ?? "Arena or enemy data did not load.");
        }

        var fights = LoadFights(arena.Value, enemies.Value);
        if (fights.Value is null)
        {
            return Result<T>.Fail(fights.Error ?? "Fight data did not load.");
        }

        return Result<T>.Ok(make(fights.Value, arena.Value, enemies.Value));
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

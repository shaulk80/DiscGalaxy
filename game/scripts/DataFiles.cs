using System;
using System.Collections.Generic;
using System.Linq;
using DiscGalaxy.Core;
using Godot;

namespace DiscGalaxy.Game;

/// <summary>
/// Reads the tuning data files under res://data and hands their text to the Core parser (decision 0004).
/// </summary>
public static class DataFiles
{
    private const string HullsPath = "res://data/hulls.json";

    /// <summary>The arenas, one file per arena, named by its id (decision 0067).</summary>
    private const string ArenasFolder = "res://data/arenas";

    /// <summary>The kinds of debris the arenas hold (decision 0068).</summary>
    private const string DebrisPath = "res://data/debris.json";

    private const string WeaponsPath = "res://data/weapons.json";

    /// <summary>The enemies, one file per kind, named by its id (decision 0050).</summary>
    private const string EnemiesFolder = "res://data/enemies";

    private const string FightsPath = "res://data/fights.json";

    private const string SoundsPath = "res://data/sounds.json";

    private const string MusicPath = "res://data/music.json";

    /// <summary>The art values judged by eye, one file per effect (decision 0049).</summary>
    public const string ArtFolder = "res://data/art";

    private const string DataExtension = "json";

    public static Result<HullCatalog> LoadHulls()
    {
        return Load(HullsPath, HullCatalog.Parse);
    }

    /// <summary>The hull a session starts with, the first in hulls.json; the checks fly or measure it.</summary>
    public static Result<ShipParameters> LoadShip()
    {
        var hulls = LoadHulls();
        return hulls.Value is null ? Result<ShipParameters>.Fail(hulls.Error ?? "Hull data did not load.") : Result<ShipParameters>.Ok(hulls.Value.First);
    }

    public static Result<DebrisCatalog> LoadDebris()
    {
        return Load(DebrisPath, DebrisCatalog.Parse);
    }

    public static Result<ArenaCatalog> LoadArenas()
    {
        var debris = LoadDebris();
        return debris.Value is null
            ? Result<ArenaCatalog>.Fail(debris.Error ?? "Debris data did not load.")
            : LoadFolder(ArenasFolder, files => ArenaCatalog.Parse(files, debris.Value));
    }

    /// <summary>The arena a session starts with, the first in data/arenas; the checks fly in it.</summary>
    public static Result<ArenaLayout> LoadArena()
    {
        var arenas = LoadArenas();
        return arenas.Value is null ? Result<ArenaLayout>.Fail(arenas.Error ?? "Arena data did not load.") : Result<ArenaLayout>.Ok(arenas.Value.First);
    }

    public static Result<WeaponCatalog> LoadWeapons()
    {
        return Load(WeaponsPath, WeaponCatalog.Parse);
    }

    public static Result<EnemyCatalog> LoadEnemies()
    {
        return LoadFolder(EnemiesFolder, EnemyCatalog.Parse);
    }

    public static Result<SoundCatalog> LoadSounds()
    {
        return Load(SoundsPath, SoundCatalog.Parse);
    }

    public static Result<MusicCatalog> LoadMusic()
    {
        return Load(MusicPath, MusicCatalog.Parse);
    }

    /// <param name="folder">The folder of the art files: <see cref="ArtFolder"/>, or a check's own.</param>
    public static Result<ArtCatalog> LoadArt(string folder)
    {
        return LoadFolder(folder, ArtCatalog.Parse);
    }

    /// <summary>The fight list; its enemies are checked against the enemy data and every one of the arenas.</summary>
    public static Result<FightList> LoadFights(ArenaCatalog arenas, EnemyCatalog enemies)
    {
        return Load(FightsPath, json => FightList.Parse(json, arenas, enemies));
    }

    /// <summary>Arena, enemy and fight data together, for the fight list and the fight; the first error wins.</summary>
    public static Result<FightList> LoadFightList()
    {
        return LoadWithFights((fights, _, _) => fights);
    }

    /// <summary>The arenas, the fights by group with what each brings (the same in every arena), and what the custom fight starts with, for the session screen; the first error wins.</summary>
    public static Result<FightOffer> LoadFightOffer()
    {
        return LoadWithFights((fights, arenas, enemies) => new FightOffer(fights.Preview(arenas.First, enemies), fights.StartingLineup(enemies), fights.RandomBudget, arenas.Arenas));
    }

    /// <summary>Reads arena, enemy and fight data, then makes what is asked from them; the first error wins.</summary>
    private static Result<T> LoadWithFights<T>(Func<FightList, ArenaCatalog, EnemyCatalog, T> make)
    {
        var arenas = LoadArenas();
        var enemies = LoadEnemies();
        if (arenas.Value is null || enemies.Value is null)
        {
            return Result<T>.Fail(arenas.Error ?? enemies.Error ?? "Arena or enemy data did not load.");
        }

        var fights = LoadFights(arenas.Value, enemies.Value);
        if (fights.Value is null)
        {
            return Result<T>.Fail(fights.Error ?? "Fight data did not load.");
        }

        return Result<T>.Ok(make(fights.Value, arenas.Value, enemies.Value));
    }

    private static Result<T> Load<T>(string path, Func<string, Result<T>> parse)
    {
        var text = ReadText(path);
        return text.Value is null ? Result<T>.Fail(text.Error ?? $"Cannot read {path}.") : parse(text.Value);
    }

    /// <summary>
    /// Reads every data file of a folder, then hands them to the Core parser sorted by name: a folder lists its files in
    /// no fixed order. The first file that cannot be read fails it.
    /// </summary>
    private static Result<T> LoadFolder<T>(string folder, Func<IReadOnlyList<DataFile>, Result<T>> parse)
    {
        using var listing = Godot.DirAccess.Open(folder);
        if (listing is null)
        {
            return Result<T>.Fail($"Cannot open {folder}: {Godot.DirAccess.GetOpenError()}");
        }

        var files = new List<DataFile>();
        foreach (var name in listing.GetFiles().Where(name => name.GetExtension() == DataExtension).Order(StringComparer.Ordinal))
        {
            var text = ReadText(folder.PathJoin(name));
            if (text.Value is null)
            {
                return Result<T>.Fail(text.Error ?? $"Cannot read {name} in {folder}.");
            }

            files.Add(new DataFile(name, text.Value));
        }

        return parse(files);
    }

    private static Result<string> ReadText(string path)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file is null)
        {
            return Result<string>.Fail($"Cannot open {path}: {Godot.FileAccess.GetOpenError()}");
        }

        return Result<string>.Ok(file.GetAsText());
    }
}

using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's data files (game/data, copied next to the tests), parsed; a parse error fails the test.</summary>
public static class GameDataFiles
{
    public static T Read<T>(string file, Func<string, Result<T>> parse)
    {
        return Parsed(parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file))));
    }

    /// <summary>Every file of a folder in game/data, such as "art", unparsed.</summary>
    public static IReadOnlyList<DataFile> Folder(string folder)
    {
        return [.. Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, folder)).Select(path => new DataFile(Path.GetFileName(path), File.ReadAllText(path)))];
    }

    public static HullCatalog Hulls()
    {
        return Read("hulls.json", HullCatalog.Parse);
    }

    /// <summary>The hull a session starts with, the first in hulls.json.</summary>
    public static ShipParameters Ship()
    {
        return Hulls().First;
    }

    public static WeaponCatalog Weapons()
    {
        return Read("weapons.json", WeaponCatalog.Parse);
    }

    public static DebrisCatalog Debris()
    {
        return Read("debris.json", DebrisCatalog.Parse);
    }

    public static ArenaCatalog Arenas()
    {
        return Parsed(ArenaCatalog.Parse(Folder("arenas"), Debris()));
    }

    /// <summary>The arena a session starts with, the asteroid field every fight was tuned in.</summary>
    public static ArenaLayout Arena()
    {
        return Arenas().First;
    }

    public static ArenaLayout Arena(string id)
    {
        var arena = Arenas().Find(id);
        Assert.NotNull(arena);
        return arena;
    }

    public static EnemyCatalog Enemies()
    {
        return Parsed(EnemyCatalog.Parse(Folder("enemies")));
    }

    public static FightList Fights()
    {
        return Read("fights.json", json => FightList.Parse(json, Arenas(), Enemies()));
    }

    public static EnemyKind Enemy(string id)
    {
        var kind = Enemies().Find(id);
        Assert.NotNull(kind);
        return kind;
    }

    private static T Parsed<T>(Result<T> result)
    {
        Assert.True(result.IsSuccess, result.Error);
        return result.Value!;
    }
}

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

    public static ArenaLayout Arena()
    {
        return Read("arena.json", ArenaLayout.Parse);
    }

    public static EnemyCatalog Enemies()
    {
        return Parsed(EnemyCatalog.Parse(Folder("enemies")));
    }

    public static FightList Fights()
    {
        return Read("fights.json", json => FightList.Parse(json, Arena(), Enemies()));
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

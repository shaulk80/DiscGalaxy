using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The game's data files (game/data, copied next to the tests), parsed; a parse error fails the test.</summary>
public static class GameDataFiles
{
    public static T Read<T>(string file, Func<string, Result<T>> parse)
    {
        var result = parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)));
        Assert.True(result.IsSuccess, result.Error);
        return result.Value!;
    }

    public static ShipParameters Ship()
    {
        return Read("ship.json", ShipParameters.Parse);
    }

    public static ArenaLayout Arena()
    {
        return Read("arena.json", ArenaLayout.Parse);
    }

    public static EnemyCatalog Enemies()
    {
        return Read("enemies.json", EnemyCatalog.Parse);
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
}

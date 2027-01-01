using System.Text.Json;
using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The "levels" of an enemy in game/data/enemies (decision 0042), on the <see cref="TestEnemies"/> written out as data.</summary>
public class EnemyLevelsTests
{
    private const string FighterLevels = """
        {
          "normal": { "gun": { "windUp": 0.4 } },
          "hard": { "gun": { "cooldown": 1 }, "aimLead": 0.5, "phases": { "run-in": { "runIn": { "fireCone": 0.3 }, "onMiss": "flank" } } }
        }
        """;

    private static Result<EnemyCatalog> Parse(EnemyKind kind, string levels)
    {
        var leveled = kind with { Levels = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(levels) };
        return EnemyCatalog.Parse([new DataFile($"{kind.Id}.json", JsonSerializer.Serialize(leveled))]);
    }

    private static EnemyKind FighterAt(Difficulty difficulty)
    {
        var catalog = Parse(TestEnemies.Fighter, FighterLevels);
        Assert.True(catalog.IsSuccess, catalog.Error);
        return catalog.Value!.At(difficulty).Value!.Enemies[0];
    }

    /// <summary>Each level starts from the enemy's own values: Hard keeps the wind-up of Easy, not Normal's.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 0.5, 2, 1, 0.2, "break-away")]
    [InlineData(Difficulty.Normal, 0.4, 2, 1, 0.2, "break-away")]
    [InlineData(Difficulty.Hard, 0.5, 1, 0.5, 0.3, "flank")]
    public void A_level_changes_only_the_values_it_names(Difficulty difficulty, double windUp, double cooldown, double aimLead, double fireCone, string onMiss)
    {
        var kind = FighterAt(difficulty);

        Assert.Equal(TestEnemies.Fighter.Gun! with { WindUp = windUp, Cooldown = cooldown }, kind.Gun);
        Assert.Equal(aimLead, kind.AimLead);
        Assert.Equal(TestEnemies.Fighter.Flight, kind.Flight);
        Assert.Equal(
            [TestEnemies.Fighter.Phases[0] with { RunIn = TestEnemies.RunIn with { FireCone = fireCone }, OnMiss = onMiss }, .. TestEnemies.Fighter.Phases.Skip(1)],
            kind.Phases);
    }

    [Fact]
    public void An_enemy_without_levels_is_the_same_at_every_level()
    {
        var hard = new EnemyCatalog([TestEnemies.Raider]).At(Difficulty.Hard);

        Assert.Equal(TestEnemies.Raider, hard.Value?.Enemies[0]);
    }

    /// <summary>A value the enemy leaves out, here self-repair, can still be given by a level.</summary>
    [Fact]
    public void A_level_can_give_a_value_the_enemy_leaves_out()
    {
        var catalog = Parse(TestEnemies.Fighter, """{ "hard": { "repair": { "delay": 1, "perSecond": 2, "share": 0.5 } } }""").Value!;

        Assert.Null(catalog.At(Difficulty.Easy).Value?.Enemies[0].Repair);
        Assert.Equal(new RepairParameters(1, 2, 0.5), catalog.At(Difficulty.Hard).Value?.Enemies[0].Repair);
    }

    /// <summary>A mortar's spots have no names, so a level gives the whole list; the rest of the mortar stays.</summary>
    [Fact]
    public void A_level_gives_a_list_other_than_the_phases_as_a_whole()
    {
        var catalog = Parse(TestEnemies.Mortar, """{ "hard": { "mortar": { "spots": [ { "lead": 0 }, { "lead": 1, "ahead": 50 } ] } } }""");

        Assert.True(catalog.IsSuccess, catalog.Error);
        var hard = Assert.IsType<MortarParameters>(catalog.Value!.At(Difficulty.Hard).Value?.Enemies[0].Mortar);
        Assert.Equal([new MortarSpot(0), new MortarSpot(1, Ahead: 50)], hard.Spots);
        Assert.Equal(TestEnemies.Salvo with { Spots = hard.Spots }, hard);
    }

    [Theory]
    [InlineData("[]", "'levels.hard.mortar.spots' must be a list of at least one spot.")]
    [InlineData("""[ { "lead": 2 } ]""", "'levels.hard.mortar.spots[0].lead' must be a number from 0 to 1.")]
    public void A_level_with_bad_spots_is_refused(string spots, string message)
    {
        var error = Parse(TestEnemies.Mortar, $$"""{ "hard": { "mortar": { "spots": {{spots}} } } }""").Error;

        Assert.Equal($"Enemy file mortar.json: {message}", error);
    }

    [Theory]
    [InlineData("""{ "easy": {} }""", "'levels' names 'easy', which is not a level with values of its own (normal, hard).")]
    [InlineData("""{ "hard": null }""", "'levels.hard' must be an object.")]
    [InlineData("""{ "hard": { "id": "other" } }""", "'levels.hard.id' must be left out: it is the same at every level.")]
    [InlineData("""{ "hard": { "hull": [] } }""", "'levels.hard.hull' must be left out: it is the same at every level.")]
    [InlineData("""{ "normal": { "hullPoints": 30 } }""", "'levels.normal.hullPoints' must be left out: it is the same at every level.")]
    [InlineData("""{ "hard": { "cost": 3 } }""", "'levels.hard.cost' must be left out: it is the same at every level.")]
    [InlineData("""{ "hard": { "gun": { "windup": 0.4 } } }""", "'levels.hard.gun.windup' is not a value of an enemy.")]
    [InlineData("""{ "hard": { "gun": null } }""", "'levels.hard.gun' must have a value, or be left out to keep the enemy's own.")]
    [InlineData("""{ "hard": { "gun": 5 } }""", "'levels.hard.gun' must be an object.")]
    [InlineData("""{ "hard": { "gun": { "windUp": 0 } } }""", "'levels.hard.gun.windUp' must be a positive number.")]
    [InlineData("""{ "hard": { "aimLead": 1.1 } }""", "'levels.hard.aimLead' must be a number from 0 to 1.")]
    [InlineData("""{ "hard": { "phases": [] } }""", "'levels.hard.phases' must be an object that names the phases it changes.")]
    [InlineData("""{ "hard": { "phases": { "rush": {} } } }""", "'levels.hard.phases' names 'rush', which is not a phase of this enemy.")]
    [InlineData("""{ "hard": { "phases": { "run-in": { "runIn": { "cone": 1 } } } } }""", "'levels.hard.phases.run-in.runIn.cone' is not a value of an enemy.")]
    [InlineData("""{ "hard": { "phases": { "run-in": { "runIn": { "fireCone": 0 } } } } }""", "'levels.hard.phases[0].runIn.fireCone' must be a positive number.")]
    [InlineData("""{ "hard": { "phases": { "regroup": { "regroup": { "scatter": { "missileReaction": -1, "speed": 100 } } } } } }""", "'levels.hard.phases[2].regroup.scatter.missileReaction' must be zero or a positive number.")]
    [InlineData("""{ "hard": { "phases": { "regroup": { "regroup": { "scatter": { "missileReaction": 0.2, "speed": 0 } } } } } }""", "'levels.hard.phases[2].regroup.scatter.speed' must be a positive number.")]
    public void A_level_with_a_bad_change_is_refused_with_its_name(string levels, string message)
    {
        Assert.Equal($"Enemy file fighter.json: {message}", Parse(TestEnemies.Fighter, levels).Error);
    }

    [Theory]
    [InlineData("""{ "missileReaction": -0.1 }""", "missileReaction' must be zero or a positive number.")]
    [InlineData("""{ "shieldWait": { "shieldReaction": -0.1, "maxSeconds": 1 } }""", "shieldWait.shieldReaction' must be zero or a positive number.")]
    [InlineData("""{ "shieldWait": { "shieldReaction": 0.3, "maxSeconds": 0 } }""", "shieldWait.maxSeconds' must be a positive number.")]
    public void A_stand_off_with_a_bad_reaction_is_refused(string standoff, string message)
    {
        var error = Parse(TestEnemies.Gunship, $$"""{ "hard": { "phases": { "stand-off": { "standoff": {{standoff}} } } } }""").Error;

        Assert.Equal($"Enemy file gunship.json: 'levels.hard.phases[0].standoff.{message}", error);
    }

    [Fact]
    public void A_hold_with_a_bad_shield_wait_is_refused()
    {
        var error = Parse(TestEnemies.Raider, """{ "hard": { "phases": { "hold": { "hold": { "shieldWait": { "shieldReaction": 0.3, "maxSeconds": -1 } } } } } }""").Error;

        Assert.Equal("Enemy file raider.json: 'levels.hard.phases[0].hold.shieldWait.maxSeconds' must be a positive number.", error);
    }

    [Fact]
    public void A_level_with_a_value_of_the_wrong_kind_is_refused_with_the_levels_name()
    {
        var error = Parse(TestEnemies.Fighter, """{ "hard": { "gun": { "windUp": "short" } } }""").Error;

        Assert.StartsWith("Enemy file fighter.json: 'levels.hard' has a value of the wrong kind: ", error);
    }

    /// <summary>The game's own levels: every enemy attacks with a shorter warning on Normal than on Easy, and a shorter one still on Hard.</summary>
    [Theory]
    [InlineData("pirate")]
    [InlineData("brakk-gunship")]
    [InlineData("rustborn-raider")]
    public void The_games_enemies_warn_shorter_at_a_harder_level(string id)
    {
        var catalog = GameDataFiles.Enemies();

        var warnings = Enum.GetValues<Difficulty>().Select(difficulty => Warning(catalog.At(difficulty).Value!.Find(id)!)).ToList();

        Assert.True(warnings[0] > warnings[1] && warnings[1] > warnings[2], string.Join(", ", warnings));
    }

    /// <summary>Signals stay honest (decision 0075): no enemy warns for less than the pirate on Hard, nor longer at a harder level.</summary>
    [Fact]
    public void No_enemy_of_the_game_warns_too_shortly_or_longer_at_a_harder_level()
    {
        const double Shortest = 0.3;
        var catalog = GameDataFiles.Enemies();

        Assert.All(catalog.Enemies, enemy =>
        {
            var warnings = Enum.GetValues<Difficulty>().Select(difficulty => Warning(catalog.At(difficulty).Value!.Find(enemy.Id)!)).ToList();
            Assert.True(warnings[2] >= Shortest && warnings[0] >= warnings[1] && warnings[1] >= warnings[2], $"{enemy.Id}: {string.Join(", ", warnings)}");
        });
    }

    /// <summary>On Easy these two aim behind a moving ship; on Normal and Hard they lead it in full (decision 0075).</summary>
    [Theory]
    [InlineData("brakk-gunship")]
    [InlineData("skarn-marksman")]
    public void The_slow_gunners_lead_the_ship_less_on_easy_only(string id)
    {
        Assert.InRange(ScriptedFights.EnemyAt(id, Difficulty.Easy).AimLead, 0.5, 0.9);
        Assert.Equal(1, ScriptedFights.EnemyAt(id, Difficulty.Normal).AimLead);
        Assert.Equal(1, ScriptedFights.EnemyAt(id, Difficulty.Hard).AimLead);
    }

    private static double Warning(EnemyKind kind)
    {
        return kind.FiringCycle?.WindUp ?? kind.Phases.First(phase => phase.Signal is not null).Signal!.Seconds;
    }
}

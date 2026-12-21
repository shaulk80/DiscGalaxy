using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// game/data/enemies.json and game/data/fights.json read into <see cref="EnemyCatalog"/> and <see cref="FightList"/>,
/// against an arena with one asteroid at (300, 0) and one practice drone at (0, 300).
/// </summary>
public class FightListTests
{
    private const string Fighter = """
        {
          "id": "fighter", "name": "Fighter",
          "hull": [ { "x": 10, "y": 0 }, { "x": -8, "y": -6 }, { "x": -8, "y": 6 } ],
          "hullPoints": 20,
          "flight": {
            "acceleration": 100, "brakeDeceleration": 50, "strafeAcceleration": 40, "maxSpeed": 200, "turnRate": 2,
            "assistDrag": 0.3, "assistMode": "sideGrip", "assistGrip": 3, "assistSteerRate": 2
          },
          "gun": { "range": 500, "windUp": 0.5, "cooldown": 2, "damage": 5, "roundSpeed": 500, "shots": 3, "shotInterval": 0.1 },
          "phases": [
            { "name": "run-in", "runIn": { "fireCone": 0.2, "breakDistance": 100, "spacing": 40, "clearance": 20, "maxSeconds": 4 }, "onSuccess": "break-away", "onMiss": "regroup" },
            { "name": "break-away", "breakAway": { "distance": 150, "spacing": 41, "clearance": 21, "maxSeconds": 5 }, "onSuccess": "regroup" },
            { "name": "regroup", "regroup": { "distance": 300, "arriveRadius": 50, "spacing": 42, "clearance": 22, "waitSeconds": 6 }, "onSuccess": "flank" },
            { "name": "flank", "flank": { "distance": 400, "arriveRadius": 60, "spacing": 43, "clearance": 23, "maxSeconds": 7 }, "onMiss": "run-in" }
          ]
        }
        """;

    private const string FighterGun = """
        "gun": { "range": 500, "windUp": 0.5, "cooldown": 2, "damage": 5, "roundSpeed": 500, "shots": 3, "shotInterval": 0.1 },
        """;

    /// <summary>The phases of a raid, in place of the fighter's, which then must have no gun.</summary>
    private const string RaidPhases = """
        "phases": [
          { "name": "hold", "hold": { "distance": 300, "waitSeconds": 1, "shipRange": 400, "clearance": 20 }, "onSuccess": "signal" },
          { "name": "signal", "signal": { "seconds": 0.5, "aimLine": 450 }, "onSuccess": "rush" },
          { "name": "rush", "rush": { "maxSeconds": 4, "loseSeconds": 0.3, "strikeRadius": 30, "strikeDamage": 10, "clearance": 21 }, "onSuccess": "retreat", "onMiss": "hold" },
          { "name": "retreat", "retreat": { "distance": 310, "clearance": 22, "maxSeconds": 2 }, "onSuccess": "hold" }
        ],
        "other": [
        """;

    private const string PartNames = "'standoff', 'runIn', 'breakAway', 'regroup', 'flank', 'hold', 'signal', 'rush', 'retreat', 'bombard', 'skirmish', 'mend'.";

    private static readonly string Raider = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", RaidPhases);

    /// <summary>The fighter with a mortar in place of its gun, and the phase that fires it in place of its own.</summary>
    private const string MortarAndPhase = """
        "mortar": {
          "range": 500, "windUp": 0.5, "cooldown": 2, "shotInterval": 0.25, "flightSeconds": 1, "damage": 10, "blastRadius": 40,
          "spots": [ { "lead": 0 }, { "lead": 1, "turn": -0.5, "apart": 50, "ahead": 30 } ]
        },
        "phases": [ { "name": "shell", "bombard": { "distance": 300, "clearance": 20 } } ],
        "other": [
        """;

    private static readonly string Mortar = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", MortarAndPhase);

    /// <summary>The fighter with a launcher in place of its gun, and the phase that fires it in place of its own.</summary>
    private const string LauncherAndPhase = """
        "launcher": {
          "range": 500, "windUp": 0.5, "cooldown": 2, "damage": 10, "blastRadius": 40, "speed": 300, "turnRate": 1.5, "flightSeconds": 4,
          "missileHull": 5, "missileRadius": 12, "shots": 2, "shotInterval": 0.25, "spread": 1
        },
        "phases": [ { "name": "circle", "skirmish": { "distance": 300, "lead": 0.5, "clearance": 20, "turnSeconds": 0.4 } } ],
        "other": [
        """;

    private static readonly string Boat = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", LauncherAndPhase);

    /// <summary>The fighter without its gun, which mends its own kind and does nothing else.</summary>
    private const string MendAndRepair = """
        "repair": { "delay": 0, "perSecond": 0, "share": 0.5 },
        "phases": [ { "name": "link", "mend": { "kinds": [ "fighter" ], "range": 200, "distance": 60, "delay": 1, "perSecond": 10, "clearance": 20, "maxSeconds": 5 } } ],
        "other": [
        """;

    private static readonly string Mender = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", MendAndRepair);

    private static readonly ArenaLayout Arena = TestArenas.OneAsteroid with { Drones = [new DronePlacement(0, 300, 10, 20)] };

    private static string Enemies(string entries)
    {
        return $$"""{ "enemies": [ {{entries}} ] }""";
    }

    private static string Fights(string entries)
    {
        return $$"""{ "fights": [ {{entries}} ] }""";
    }

    [Fact]
    public void The_games_enemy_and_fight_data_are_valid()
    {
        var arena = ArenaLayout.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "arena.json")));
        var catalog = EnemyCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "enemies.json")));
        Assert.True(catalog.IsSuccess, catalog.Error);

        var fights = FightList.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fights.json")), arena.Value!, catalog.Value!);

        Assert.True(fights.IsSuccess, fights.Error);
    }

    [Fact]
    public void The_enemy_data_reads_every_value()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Fighter));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(3, kind.Gun?.Shots);
        Assert.Equal(FlightAssistMode.SideGrip, kind.Flight.AssistMode);
        Assert.Null(kind.Flight.Afterburner);
        Assert.Equal(
            [
                new EnemyPhase("run-in", RunIn: new RunInPart(0.2, 100, 40, 20, 4), OnSuccess: "break-away", OnMiss: "regroup"),
                new EnemyPhase("break-away", BreakAway: new BreakAwayPart(150, 41, 21, 5), OnSuccess: "regroup"),
                new EnemyPhase("regroup", Regroup: new RegroupPart(300, 50, 42, 22, 6), OnSuccess: "flank"),
                new EnemyPhase("flank", Flank: new FlankPart(400, 60, 43, 23, 7), OnMiss: "run-in"),
            ],
            kind.Phases);
    }

    [Theory]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 0", "'enemies[0].hullPoints' must be a positive number.")]
    [InlineData("\"shots\": 3, \"shotInterval\": 0.1", "\"shots\": 3", "'enemies[0].gun.shotInterval' must be a positive number.")]
    [InlineData("\"turnRate\": 2", "\"turnRate\": -2", "'enemies[0].flight.turnRate' must be a positive number.")]
    [InlineData("\"fireCone\": 0.2", "\"fireCone\": 0", "'enemies[0].phases[0].runIn.fireCone' must be a positive number.")]
    [InlineData("\"breakDistance\": 100", "\"breakDistance\": 0", "'enemies[0].phases[0].runIn.breakDistance' must be a positive number.")]
    [InlineData("\"spacing\": 40", "\"spacing\": -1", "'enemies[0].phases[0].runIn.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'enemies[0].phases[0].runIn.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 4", "\"maxSeconds\": 0", "'enemies[0].phases[0].runIn.maxSeconds' must be a positive number.")]
    [InlineData("\"distance\": 150", "\"distance\": 0", "'enemies[0].phases[1].breakAway.distance' must be a positive number.")]
    [InlineData("\"spacing\": 41", "\"spacing\": -1", "'enemies[0].phases[1].breakAway.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 21", "\"clearance\": -1", "'enemies[0].phases[1].breakAway.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 5", "\"maxSeconds\": 0", "'enemies[0].phases[1].breakAway.maxSeconds' must be a positive number.")]
    [InlineData("\"distance\": 300", "\"distance\": 0", "'enemies[0].phases[2].regroup.distance' must be a positive number.")]
    [InlineData("\"arriveRadius\": 50", "\"arriveRadius\": 0", "'enemies[0].phases[2].regroup.arriveRadius' must be a positive number.")]
    [InlineData("\"spacing\": 42", "\"spacing\": -1", "'enemies[0].phases[2].regroup.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 22", "\"clearance\": -1", "'enemies[0].phases[2].regroup.clearance' must be zero or a positive number.")]
    [InlineData("\"waitSeconds\": 6", "\"waitSeconds\": 0", "'enemies[0].phases[2].regroup.waitSeconds' must be a positive number.")]
    [InlineData("\"distance\": 400", "\"distance\": 0", "'enemies[0].phases[3].flank.distance' must be a positive number.")]
    [InlineData("\"arriveRadius\": 60", "\"arriveRadius\": 0", "'enemies[0].phases[3].flank.arriveRadius' must be a positive number.")]
    [InlineData("\"spacing\": 43", "\"spacing\": -1", "'enemies[0].phases[3].flank.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 23", "\"clearance\": -1", "'enemies[0].phases[3].flank.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 7", "\"maxSeconds\": 0", "'enemies[0].phases[3].flank.maxSeconds' must be a positive number.")]
    [InlineData("\"phases\": [", "\"phases\": null, \"other\": [", "'enemies[0].phases' must be a list of at least one phase.")]
    [InlineData("\"phases\": [", "\"phases\": [], \"other\": [", "'enemies[0].phases' must be a list of at least one phase.")]
    [InlineData("\"phases\": [", "\"phases\": [ null ], \"other\": [", "'enemies[0].phases[0]' must be an object.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\" } ], \"other\": [", "'enemies[0].phases[0]' must have one part: " + PartNames)]
    [InlineData("\"name\": \"run-in\",", "\"name\": \"run-in\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 },", "'enemies[0].phases[0]' must have one part: " + PartNames)]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \" \", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } } ], \"other\": [", "'enemies[0].phases[0].name' must be a text.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 0, \"clearance\": 10 } } ], \"other\": [", "'enemies[0].phases[0].standoff.keepDistance' must be a positive number.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 }, \"onSuccess\": \"b\" } ], \"other\": [", "'enemies[0].phases[0].onSuccess' names 'b', which is not a phase of this enemy.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 }, \"onMiss\": \"b\" }, null ], \"other\": [", "'enemies[0].phases[0].onMiss' names 'b', which is not a phase of this enemy.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } }, { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } } ], \"other\": [", "'enemies[0].phases' has more than one phase named 'a'.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"frontShield\": { \"halfAngle\": 0 }", "'enemies[0].frontShield.halfAngle' must be a positive number.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"frontShield\": { \"halfAngle\": 3.2 }", "'enemies[0].frontShield.halfAngle' must be less than pi.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"mass\": 0", "'enemies[0].mass' must be a positive number.")]
    [InlineData("\"shotInterval\": 0.1", "\"shotInterval\": 0.1, \"aimLine\": -5", "'enemies[0].gun.aimLine' must be a positive number.")]
    [InlineData("\"gun\": { \"range\": 500, \"windUp\": 0.5, \"cooldown\": 2, \"damage\": 5, \"roundSpeed\": 500, \"shots\": 3, \"shotInterval\": 0.1 },", "", "'enemies[0].gun' must be an object.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"signal\": { \"seconds\": 1, \"aimLine\": 400 } } ], \"other\": [", "'enemies[0].gun' must be left out: no phase fires it.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"repair\": { \"delay\": 1, \"perSecond\": 1, \"share\": 2 }", "'enemies[0].repair.share' must be a number from 0 to 1.")]
    [InlineData("{ \"x\": -8, \"y\": 6 } ]", "{ \"x\": -8, \"y\": -6 } ]", "'enemies[0].hull' must enclose an area (its corners must not lie on one line).")]
    public void Enemy_data_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Fighter.Replace(good, bad)));

        Assert.Equal($"Enemy data: {message}", catalog.Error);
    }

    [Theory]
    [InlineData("\"distance\": 300", "\"distance\": 0", "'enemies[0].phases[0].hold.distance' must be a positive number.")]
    [InlineData("\"waitSeconds\": 1", "\"waitSeconds\": -1", "'enemies[0].phases[0].hold.waitSeconds' must be zero or a positive number.")]
    [InlineData("\"shipRange\": 400", "\"shipRange\": 300", "'enemies[0].phases[0].hold.shipRange' must be above 'distance'.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'enemies[0].phases[0].hold.clearance' must be zero or a positive number.")]
    [InlineData("\"seconds\": 0.5", "\"seconds\": 0", "'enemies[0].phases[1].signal.seconds' must be a positive number.")]
    [InlineData("\"aimLine\": 450", "\"aimLine\": 0", "'enemies[0].phases[1].signal.aimLine' must be a positive number.")]
    [InlineData("\"maxSeconds\": 4", "\"maxSeconds\": 0", "'enemies[0].phases[2].rush.maxSeconds' must be a positive number.")]
    [InlineData("\"loseSeconds\": 0.3", "\"loseSeconds\": 0", "'enemies[0].phases[2].rush.loseSeconds' must be a positive number.")]
    [InlineData("\"strikeRadius\": 30", "\"strikeRadius\": 0", "'enemies[0].phases[2].rush.strikeRadius' must be a positive number.")]
    [InlineData("\"strikeDamage\": 10", "\"strikeDamage\": 0", "'enemies[0].phases[2].rush.strikeDamage' must be a positive number.")]
    [InlineData("\"clearance\": 21", "\"clearance\": -1", "'enemies[0].phases[2].rush.clearance' must be zero or a positive number.")]
    [InlineData("\"distance\": 310", "\"distance\": 0", "'enemies[0].phases[3].retreat.distance' must be a positive number.")]
    [InlineData("\"clearance\": 22", "\"clearance\": -1", "'enemies[0].phases[3].retreat.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 2", "\"maxSeconds\": 0", "'enemies[0].phases[3].retreat.maxSeconds' must be a positive number.")]
    public void Raid_phases_with_a_bad_value_are_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Raider.Replace(good, bad)));

        Assert.Equal($"Enemy data: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_mortar_and_its_phase()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Mortar));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        var mortar = Assert.IsType<MortarParameters>(kind.Mortar);
        Assert.Equal([new MortarSpot(0), new MortarSpot(1, -0.5, 50, 30)], mortar.Spots);
        Assert.Equal(new MortarParameters(500, 0.5, 2, 0.25, 1, 10, 40, mortar.Spots), mortar);
        Assert.Equal([new EnemyPhase("shell", Bombard: new BombardPart(300, 20))], kind.Phases);
    }

    [Theory]
    [InlineData("\"range\": 500", "\"range\": 0", "'enemies[0].mortar.range' must be a positive number.")]
    [InlineData("\"windUp\": 0.5", "\"windUp\": 0", "'enemies[0].mortar.windUp' must be a positive number.")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1", "'enemies[0].mortar.cooldown' must be zero or a positive number.")]
    [InlineData("\"shotInterval\": 0.25", "\"shotInterval\": 0", "'enemies[0].mortar.shotInterval' must be a positive number.")]
    [InlineData("\"flightSeconds\": 1", "\"flightSeconds\": 0", "'enemies[0].mortar.flightSeconds' must be a positive number.")]
    [InlineData("\"damage\": 10", "\"damage\": 0", "'enemies[0].mortar.damage' must be a positive number.")]
    [InlineData("\"blastRadius\": 40", "\"blastRadius\": 0", "'enemies[0].mortar.blastRadius' must be a positive number.")]
    [InlineData("\"spots\": [", "\"spots\": [], \"other\": [", "'enemies[0].mortar.spots' must be a list of at least one spot.")]
    [InlineData("\"spots\": [", "\"spots\": null, \"other\": [", "'enemies[0].mortar.spots' must be a list of at least one spot.")]
    [InlineData("\"lead\": 1", "\"lead\": 2", "'enemies[0].mortar.spots[1].lead' must be a number from 0 to 1.")]
    [InlineData("\"turn\": -0.5", "\"turn\": -1.6", "'enemies[0].mortar.spots[1].turn' must be a number between minus and plus a quarter turn (pi / 2).")]
    [InlineData("\"apart\": 50", "\"apart\": -1", "'enemies[0].mortar.spots[1].apart' must be zero or a positive number.")]
    [InlineData("\"ahead\": 30", "\"ahead\": -1", "'enemies[0].mortar.spots[1].ahead' must be zero or a positive number.")]
    [InlineData("\"turn\": -0.5, ", "", "'enemies[0].mortar.spots[1].apart' needs a 'turn', which says to which side.")]
    [InlineData("\"distance\": 300, \"clearance\": 20", "\"distance\": 0, \"clearance\": 20", "'enemies[0].phases[0].bombard.distance' must be a positive number.")]
    [InlineData("\"distance\": 300, \"clearance\": 20", "\"distance\": 300, \"clearance\": -1", "'enemies[0].phases[0].bombard.clearance' must be zero or a positive number.")]
    [InlineData("\"mortar\": {", "\"unknown\": {", "'enemies[0].mortar' must be an object.")]
    [InlineData("\"bombard\": {", "\"signal\": { \"seconds\": 1, \"aimLine\": 400 }, \"unknown\": {", "'enemies[0].mortar' must be left out: no phase fires it.")]
    [InlineData("\"phases\": [", "\"gun\": { \"range\": 500, \"windUp\": 0.5, \"cooldown\": 2, \"damage\": 5, \"roundSpeed\": 500 }, \"phases\": [ { \"name\": \"gun\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } },", "'enemies[0]' must have only one of 'gun', 'mortar' and 'launcher'.")]
    public void A_mortar_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Mortar.Replace(good, bad)));

        Assert.Equal($"Enemy data: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_launcher_and_its_phase()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Boat));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(new LauncherParameters(500, 0.5, 2, 10, 40, 300, 1.5, 4, 5, 12, 2, 0.25, 1), kind.Launcher);
        Assert.Equal([new EnemyPhase("circle", Skirmish: new SkirmishPart(300, 0.5, 20, 0.4))], kind.Phases);
    }

    [Theory]
    [InlineData("\"range\": 500", "\"range\": 0", "'enemies[0].launcher.range' must be a positive number.")]
    [InlineData("\"windUp\": 0.5", "\"windUp\": 0", "'enemies[0].launcher.windUp' must be a positive number.")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1", "'enemies[0].launcher.cooldown' must be zero or a positive number.")]
    [InlineData("\"damage\": 10", "\"damage\": 0", "'enemies[0].launcher.damage' must be a positive number.")]
    [InlineData("\"blastRadius\": 40", "\"blastRadius\": 0", "'enemies[0].launcher.blastRadius' must be a positive number.")]
    [InlineData("\"speed\": 300", "\"speed\": 0", "'enemies[0].launcher.speed' must be a positive number.")]
    [InlineData("\"turnRate\": 1.5", "\"turnRate\": -1", "'enemies[0].launcher.turnRate' must be zero or a positive number.")]
    [InlineData("\"flightSeconds\": 4", "\"flightSeconds\": 0", "'enemies[0].launcher.flightSeconds' must be a positive number.")]
    [InlineData("\"missileHull\": 5", "\"missileHull\": 0", "'enemies[0].launcher.missileHull' must be a positive number.")]
    [InlineData("\"missileRadius\": 12", "\"missileRadius\": 0", "'enemies[0].launcher.missileRadius' must be a positive number.")]
    [InlineData("\"shots\": 2", "\"shots\": 0", "'enemies[0].launcher.shots' must be a number of at least 1.")]
    [InlineData("\"shotInterval\": 0.25", "\"shotInterval\": 0", "'enemies[0].launcher.shotInterval' must be a positive number.")]
    [InlineData("\"spread\": 1", "\"spread\": 4", "'enemies[0].launcher.spread' must be a number from 0 to 3.")]
    [InlineData("\"distance\": 300, \"lead\"", "\"distance\": 0, \"lead\"", "'enemies[0].phases[0].skirmish.distance' must be a positive number.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 0", "'enemies[0].phases[0].skirmish.lead' must be a number above 0 and below pi.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 3.2", "'enemies[0].phases[0].skirmish.lead' must be a number above 0 and below pi.")]
    [InlineData("\"lead\": 0.5, \"clearance\": 20", "\"lead\": 0.5, \"clearance\": -1", "'enemies[0].phases[0].skirmish.clearance' must be zero or a positive number.")]
    [InlineData("\"turnSeconds\": 0.4", "\"turnSeconds\": -1", "'enemies[0].phases[0].skirmish.turnSeconds' must be zero or a positive number.")]
    [InlineData("\"launcher\": {", "\"unknown\": {", "'enemies[0].launcher' must be an object.")]
    [InlineData("\"skirmish\": {", "\"signal\": { \"seconds\": 1, \"aimLine\": 400 }, \"unknown\": {", "'enemies[0].launcher' must be left out: no phase fires it.")]
    public void A_launcher_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Boat.Replace(good, bad)));

        Assert.Equal($"Enemy data: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_mender_that_does_not_repair_itself()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Mender));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        var mend = Assert.IsType<MendPart>(Assert.Single(kind.Phases).Mend);
        Assert.Equal(["fighter"], mend.Kinds);
        Assert.Equal(new MendPart(mend.Kinds, 200, 60, 1, 10, 20, 5), mend);
        Assert.Equal(new RepairParameters(0, 0, 0.5), kind.Repair);
    }

    [Theory]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": []", "'enemies[0].phases[0].mend.kinds' must be a list of at least one enemy id.")]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": null", "'enemies[0].phases[0].mend.kinds' must be a list of at least one enemy id.")]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": [ \"fighter\", null ]", "'enemies[0].phases[0].mend.kinds[1]' must be a text.")]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": [ \"ghost\" ]", "'fighter' mends 'ghost', which is not an enemy with a 'repair' object.")]
    [InlineData("\"range\": 200", "\"range\": 0", "'enemies[0].phases[0].mend.range' must be a positive number.")]
    [InlineData("\"range\": 200", "\"range\": 60", "'enemies[0].phases[0].mend.range' must be above 'distance'.")]
    [InlineData("\"distance\": 60", "\"distance\": 0", "'enemies[0].phases[0].mend.distance' must be a positive number.")]
    [InlineData("\"delay\": 1", "\"delay\": -1", "'enemies[0].phases[0].mend.delay' must be zero or a positive number.")]
    [InlineData("\"perSecond\": 10", "\"perSecond\": 0", "'enemies[0].phases[0].mend.perSecond' must be a positive number.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'enemies[0].phases[0].mend.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 5", "\"maxSeconds\": 0", "'enemies[0].phases[0].mend.maxSeconds' must be a positive number.")]
    [InlineData("\"repair\": {", "\"unknown\": {", "'enemies[0].repair' must be an object.")]
    [InlineData("\"perSecond\": 0", "\"perSecond\": -1", "'enemies[0].repair.perSecond' must be zero or a positive number.")]
    public void A_mender_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Mender.Replace(good, bad)));

        Assert.Equal($"Enemy data: {message}", catalog.Error);
    }

    /// <summary>An enemy without a gun shows its signal's line, and the ring of its rush's strike.</summary>
    [Fact]
    public void The_enemy_data_reads_the_phases_of_a_raid()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Raider));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(
            [
                new EnemyPhase("hold", Hold: new HoldPart(300, 1, 400, 20), OnSuccess: "signal"),
                new EnemyPhase("signal", Signal: new SignalPart(0.5, 450), OnSuccess: "rush"),
                new EnemyPhase("rush", Rush: new RushPart(4, 0.3, 30, 10, 21), OnSuccess: "retreat", OnMiss: "hold"),
                new EnemyPhase("retreat", Retreat: new RetreatPart(310, 22, 2), OnSuccess: "hold"),
            ],
            kind.Phases);
        Assert.Equal(450, kind.AimLine);
        Assert.Equal(30, kind.StrikeRadius);
    }

    [Fact]
    public void The_enemy_data_reads_the_phases_in_order()
    {
        var phases = """
            "phases": [
              { "name": "far", "standoff": { "fireCone": 0.1, "keepDistance": 300, "clearance": 10 }, "onSuccess": "near", "onMiss": "far" },
              { "name": "near", "standoff": { "fireCone": 0.2, "keepDistance": 100, "clearance": 20 } }
            ],
            "other": [
            """;

        var catalog = EnemyCatalog.Parse(Enemies(Fighter.Replace("\"phases\": [", phases)));

        Assert.Equal(
            [
                new EnemyPhase("far", new StandoffPart(0.1, 300, 10), OnSuccess: "near", OnMiss: "far"),
                new EnemyPhase("near", new StandoffPart(0.2, 100, 20)),
            ],
            catalog.Value?.Find("fighter")?.Phases);
    }

    [Fact]
    public void Two_enemies_with_one_id_are_refused()
    {
        var catalog = EnemyCatalog.Parse(Enemies($"{Fighter}, {Fighter}"));

        Assert.Equal("Enemy data: The id 'fighter' is used by more than one enemy.", catalog.Error);
    }

    [Fact]
    public void A_fight_brings_the_drones_first_then_its_enemies_facing_the_center()
    {
        var json = Fights("""
            { "id": "training", "name": "Training", "drones": true },
            { "id": "mixed", "name": "Mixed", "drones": true, "enemies": [ { "enemy": "fighter", "x": -500, "y": 0 } ] }
            """);

        var list = FightList.Parse(json, Arena, TestEnemies.Catalog);
        var targets = list.Value!.Find("mixed").Targets(Arena, TestEnemies.Catalog).Value!;

        Assert.Equal(["training", "mixed"], list.Value.Fights.Select(fight => fight.Id));
        Assert.IsType<Drone>(targets[0]);
        var enemy = Assert.IsType<Enemy>(targets[1]);
        Assert.Equal(new Vec2(-500, 0), enemy.Position);
        Assert.Equal(0, enemy.Motion.Heading, 9);
    }

    [Fact]
    public void Several_enemies_of_one_entry_start_in_a_row_across_the_line_to_the_center()
    {
        var json = Fights("""{ "id": "row", "name": "Row", "enemies": [ { "enemy": "fighter", "x": -500, "y": 0, "count": 3, "spread": 50 } ] }""");

        var targets = FightList.Parse(json, Arena, TestEnemies.Catalog).Value!.Find("row").Targets(Arena, TestEnemies.Catalog).Value!;

        var enemies = targets.Cast<Enemy>().ToList();
        Assert.Equal([50.0, 0.0, -50.0], enemies.Select(enemy => Math.Round(enemy.Position.Y, 9)));
        Assert.All(enemies, enemy => Assert.Equal(-500, enemy.Position.X, 9));
        Assert.All(enemies, enemy => Assert.Equal((enemy.Position * -1).Angle, enemy.Motion.Heading, 9));
    }

    [Theory]
    [InlineData("mixed", "mixed")]
    [InlineData("unknown", "training")]
    [InlineData(null, "training")]
    public void An_unknown_fight_id_picks_the_first_fight(string? id, string expected)
    {
        var json = Fights("""
            { "id": "training", "name": "Training", "drones": true },
            { "id": "mixed", "name": "Mixed", "enemies": [ { "enemy": "fighter", "x": -500, "y": 0 } ] }
            """);

        var list = FightList.Parse(json, Arena, TestEnemies.Catalog).Value!;

        Assert.Equal(expected, list.Find(id).Id);
    }

    [Theory]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "ghost", "x": -500, "y": 0 } ] }""", "'fights[0].enemies[0].enemy' names 'ghost', which enemy data does not have.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": 290, "y": 0 } ] }""", "'fights[0].enemies[0]' must start inside the wall and clear of the asteroids.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": 995, "y": 0 } ] }""", "'fights[0].enemies[0]' must start inside the wall and clear of the asteroids.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": 5, "y": 0 } ] }""", "'fights[0].enemies[0]' must not cover the arena center, where the ship starts.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": -500, "y": 0, "count": 0 } ] }""", "'fights[0].enemies[0].count' must be a number of at least 1.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": -500, "y": 0, "count": 2 } ] }""", "'fights[0].enemies[0].spread' must be a positive number.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": 300, "y": -120, "count": 3, "spread": 100 } ] }""", "'fights[0].enemies[0]' must start inside the wall and clear of the asteroids.")]
    [InlineData("""{ "id": "a", "name": "A", "enemies": [ { "enemy": "fighter", "x": -500, "y": 0 }, { "enemy": "fighter", "x": -500, "y": 15 } ] }""", "'fights[0]' must start its enemies apart: the circles around their hulls may not overlap.")]
    [InlineData("""{ "id": "a", "name": "A" }""", "'fights[0]' must have a target: practice drones ('drones': true, with drones in arena data), 'enemies' or 'random'.")]
    [InlineData("""{ "id": "a", "name": "A", "drones": true }, { "id": "a", "name": "B", "drones": true }""", "The id 'a' is used by more than one fight.")]
    public void A_fight_list_with_a_bad_fight_is_refused_with_its_name(string entries, string message)
    {
        var list = FightList.Parse(Fights(entries), Arena, TestEnemies.Catalog);

        Assert.Equal($"Fight data: {message}", list.Error);
    }
}

using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>
/// The files of game/data/enemies and game/data/fights.json read into <see cref="EnemyCatalog"/> and <see cref="FightList"/>,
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

    private const string PartNames = "'standoff', 'runIn', 'breakAway', 'regroup', 'flank', 'hold', 'signal', 'rush', 'retreat', 'bombard', 'skirmish', 'mend', 'lay', 'throw', 'ambush', 'teleport', 'snipe'.";

    private static readonly string Raider = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", RaidPhases);

    /// <summary>A mine layer in place of the fighter's gun, and the phase that fires it in place of its own.</summary>
    private const string LayerAndPhase = """
        "layer": {
          "range": 500, "windUp": 0.5, "cooldown": 2, "damage": 10, "blastRadius": 40, "triggerRadius": 30, "armSeconds": 1, "lifeSeconds": 8,
          "creepSpeed": 20, "mineHull": 5, "mineRadius": 12, "cap": 4, "shots": 2, "shotInterval": 0.25
        },
        "phases": [ { "name": "mine", "lay": { "distance": 300, "lead": 0.5, "clearance": 20, "spacing": 44 } } ],
        "other": [
        """;

    /// <summary>A thrower in place of the fighter's gun, and the phase that fires it in place of its own.</summary>
    private const string ThrowerAndPhase = """
        "thrower": {
          "range": 300, "windUp": 0.5, "steady": 0.2, "cooldown": 2, "damage": 10, "radius": 20, "reach": 400, "outSeconds": 1, "hangSeconds": 0.25
        },
        "phases": [ { "name": "branch", "throw": { "distance": 200, "nearDistance": 80, "lead": 0.5, "slideSpeed": 30, "fireCone": 0.1, "clearance": 20, "spacing": 45 } } ],
        "other": [
        """;

    /// <summary>A cloak beside the fighter's gun, and the phase that strikes out of it in place of its own.</summary>
    private const string CloakAndPhase = """
        "cloak": { "seconds": 4, "recover": 5, "settle": 0.5, "speed": 300, "sound": "on", "offSound": "off", "evade": { "missileReaction": 0.7, "hullLost": 9, "cooldown": 8 } },
        "phases": [ {
          "name": "hunt",
          "ambush": { "distance": 300, "cloakRange": 400, "stalkSeconds": 1, "strikeDistance": 150, "lead": 0.5, "fireCone": 0.1, "steady": 0.25, "clearance": 20, "spacing": 46 }
        } ],
        "other": [
        """;

    /// <summary>The phases of a marksman in place of the fighter's, with its gun.</summary>
    private const string TeleportAndSnipe = """
        "phases": [
          {
            "name": "jump",
            "teleport": { "distance": 300, "recharge": 3, "markSeconds": 0.8, "shipRoom": 100, "lead": 0.5, "clearance": 20, "verticalDistance": 200, "series": 3, "quickRecharge": 0.25, "evade": { "missileReaction": 0.7, "markSeconds": 0.6, "cooldown": 9 }, "sound": "mark", "jumpSound": "land" },
            "onSuccess": "shot"
          },
          { "name": "shot", "snipe": { "fireCone": 0.1, "steady": 0.25, "maxSeconds": 2 }, "onSuccess": "jump", "onMiss": "jump" }
        ],
        "other": [
        """;

    private static readonly string Marksman = Fighter.Replace("\"phases\": [", TeleportAndSnipe);

    private static readonly string Stalker = Fighter.Replace("\"phases\": [", CloakAndPhase);

    private static readonly string Verger = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", ThrowerAndPhase);

    private static readonly string Minelayer = Fighter.Replace(FighterGun, "").Replace("\"phases\": [", LayerAndPhase);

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

    /// <summary>One enemy file; every enemy of these tests has the id "fighter".</summary>
    private static IReadOnlyList<DataFile> Enemies(string fighter)
    {
        return [new DataFile("fighter.json", fighter)];
    }

    private static string Fights(string entries)
    {
        return $$"""{ "fights": [ {{entries}} ] }""";
    }

    [Fact]
    public void The_games_enemy_and_fight_data_are_valid()
    {
        var fights = GameDataFiles.Fights();

        Assert.NotEmpty(fights.Fights);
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
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 0", "'hullPoints' must be a positive number.")]
    [InlineData("\"shots\": 3, \"shotInterval\": 0.1", "\"shots\": 3", "'gun.shotInterval' must be a positive number.")]
    [InlineData("\"turnRate\": 2", "\"turnRate\": -2", "'flight.turnRate' must be a positive number.")]
    [InlineData("\"fireCone\": 0.2", "\"fireCone\": 0", "'phases[0].runIn.fireCone' must be a positive number.")]
    [InlineData("\"breakDistance\": 100", "\"breakDistance\": 0", "'phases[0].runIn.breakDistance' must be a positive number.")]
    [InlineData("\"spacing\": 40", "\"spacing\": -1", "'phases[0].runIn.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'phases[0].runIn.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 4", "\"maxSeconds\": 0", "'phases[0].runIn.maxSeconds' must be a positive number.")]
    [InlineData("\"distance\": 150", "\"distance\": 0", "'phases[1].breakAway.distance' must be a positive number.")]
    [InlineData("\"spacing\": 41", "\"spacing\": -1", "'phases[1].breakAway.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 21", "\"clearance\": -1", "'phases[1].breakAway.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 5", "\"maxSeconds\": 0", "'phases[1].breakAway.maxSeconds' must be a positive number.")]
    [InlineData("\"distance\": 300", "\"distance\": 0", "'phases[2].regroup.distance' must be a positive number.")]
    [InlineData("\"arriveRadius\": 50", "\"arriveRadius\": 0", "'phases[2].regroup.arriveRadius' must be a positive number.")]
    [InlineData("\"spacing\": 42", "\"spacing\": -1", "'phases[2].regroup.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 22", "\"clearance\": -1", "'phases[2].regroup.clearance' must be zero or a positive number.")]
    [InlineData("\"waitSeconds\": 6", "\"waitSeconds\": 0", "'phases[2].regroup.waitSeconds' must be a positive number.")]
    [InlineData("\"distance\": 400", "\"distance\": 0", "'phases[3].flank.distance' must be a positive number.")]
    [InlineData("\"arriveRadius\": 60", "\"arriveRadius\": 0", "'phases[3].flank.arriveRadius' must be a positive number.")]
    [InlineData("\"spacing\": 43", "\"spacing\": -1", "'phases[3].flank.spacing' must be zero or a positive number.")]
    [InlineData("\"clearance\": 23", "\"clearance\": -1", "'phases[3].flank.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 7", "\"maxSeconds\": 0", "'phases[3].flank.maxSeconds' must be a positive number.")]
    [InlineData("\"phases\": [", "\"phases\": null, \"other\": [", "'phases' must be a list of at least one phase.")]
    [InlineData("\"phases\": [", "\"phases\": [], \"other\": [", "'phases' must be a list of at least one phase.")]
    [InlineData("\"phases\": [", "\"phases\": [ null ], \"other\": [", "'phases[0]' must be an object.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\" } ], \"other\": [", "'phases[0]' must have one part: " + PartNames)]
    [InlineData("\"name\": \"run-in\",", "\"name\": \"run-in\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 },", "'phases[0]' must have one part: " + PartNames)]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \" \", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } } ], \"other\": [", "'phases[0].name' must be a text.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 0, \"clearance\": 10 } } ], \"other\": [", "'phases[0].standoff.keepDistance' must be a positive number.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 }, \"onSuccess\": \"b\" } ], \"other\": [", "'phases[0].onSuccess' names 'b', which is not a phase of this enemy.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 }, \"onMiss\": \"b\" }, null ], \"other\": [", "'phases[0].onMiss' names 'b', which is not a phase of this enemy.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } }, { \"name\": \"a\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } } ], \"other\": [", "'phases' has more than one phase named 'a'.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"frontShield\": { \"halfAngle\": 0 }", "'frontShield.halfAngle' must be a positive number.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"frontShield\": { \"halfAngle\": 3.2 }", "'frontShield.halfAngle' must be less than pi.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"mass\": 0", "'mass' must be a positive number.")]
    [InlineData("\"shotInterval\": 0.1", "\"shotInterval\": 0.1, \"aimLine\": -5", "'gun.aimLine' must be a positive number.")]
    [InlineData("\"shotInterval\": 0.1", "\"shotInterval\": 0.1, \"sound\": \"\"", "'gun.sound' must be a text.")]
    [InlineData("\"shotInterval\": 0.1", "\"shotInterval\": 0.1, \"windUpSound\": \"\"", "'gun.windUpSound' must be a text.")]
    [InlineData("\"gun\": { \"range\": 500, \"windUp\": 0.5, \"cooldown\": 2, \"damage\": 5, \"roundSpeed\": 500, \"shots\": 3, \"shotInterval\": 0.1 },", "", "'gun' must be an object.")]
    [InlineData("\"phases\": [", "\"phases\": [ { \"name\": \"a\", \"signal\": { \"seconds\": 1, \"aimLine\": 400 } } ], \"other\": [", "'gun' must be left out: no phase fires it.")]
    [InlineData("\"hullPoints\": 20", "\"hullPoints\": 20, \"repair\": { \"delay\": 1, \"perSecond\": 1, \"share\": 2 }", "'repair.share' must be a number from 0 to 1.")]
    [InlineData("{ \"x\": -8, \"y\": 6 } ]", "{ \"x\": -8, \"y\": -6 } ]", "'hull' must enclose an area (its corners must not lie on one line).")]
    public void Enemy_data_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Fighter.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
    }

    [Theory]
    [InlineData("\"distance\": 300", "\"distance\": 0", "'phases[0].hold.distance' must be a positive number.")]
    [InlineData("\"waitSeconds\": 1", "\"waitSeconds\": -1", "'phases[0].hold.waitSeconds' must be zero or a positive number.")]
    [InlineData("\"shipRange\": 400", "\"shipRange\": 300", "'phases[0].hold.shipRange' must be above 'distance'.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'phases[0].hold.clearance' must be zero or a positive number.")]
    [InlineData("\"seconds\": 0.5", "\"seconds\": 0", "'phases[1].signal.seconds' must be a positive number.")]
    [InlineData("\"aimLine\": 450", "\"aimLine\": 0", "'phases[1].signal.aimLine' must be a positive number.")]
    [InlineData("\"maxSeconds\": 4", "\"maxSeconds\": 0", "'phases[2].rush.maxSeconds' must be a positive number.")]
    [InlineData("\"loseSeconds\": 0.3", "\"loseSeconds\": 0", "'phases[2].rush.loseSeconds' must be a positive number.")]
    [InlineData("\"strikeRadius\": 30", "\"strikeRadius\": 0", "'phases[2].rush.strikeRadius' must be a positive number.")]
    [InlineData("\"strikeDamage\": 10", "\"strikeDamage\": 0", "'phases[2].rush.strikeDamage' must be a positive number.")]
    [InlineData("\"clearance\": 21", "\"clearance\": -1", "'phases[2].rush.clearance' must be zero or a positive number.")]
    [InlineData("\"distance\": 310", "\"distance\": 0", "'phases[3].retreat.distance' must be a positive number.")]
    [InlineData("\"clearance\": 22", "\"clearance\": -1", "'phases[3].retreat.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 2", "\"maxSeconds\": 0", "'phases[3].retreat.maxSeconds' must be a positive number.")]
    public void Raid_phases_with_a_bad_value_are_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Raider.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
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
    [InlineData("\"range\": 500", "\"range\": 0", "'mortar.range' must be a positive number.")]
    [InlineData("\"range\": 500", "\"range\": 500, \"sound\": \"\"", "'mortar.sound' must be a text.")]
    [InlineData("\"range\": 500", "\"range\": 500, \"windUpSound\": \"\"", "'mortar.windUpSound' must be a text.")]
    [InlineData("\"windUp\": 0.5", "\"windUp\": 0", "'mortar.windUp' must be a positive number.")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1", "'mortar.cooldown' must be zero or a positive number.")]
    [InlineData("\"shotInterval\": 0.25", "\"shotInterval\": 0", "'mortar.shotInterval' must be a positive number.")]
    [InlineData("\"flightSeconds\": 1", "\"flightSeconds\": 0", "'mortar.flightSeconds' must be a positive number.")]
    [InlineData("\"damage\": 10", "\"damage\": 0", "'mortar.damage' must be a positive number.")]
    [InlineData("\"blastRadius\": 40", "\"blastRadius\": 0", "'mortar.blastRadius' must be a positive number.")]
    [InlineData("\"spots\": [", "\"spots\": [], \"other\": [", "'mortar.spots' must be a list of at least one spot.")]
    [InlineData("\"spots\": [", "\"spots\": null, \"other\": [", "'mortar.spots' must be a list of at least one spot.")]
    [InlineData("\"lead\": 1", "\"lead\": 2", "'mortar.spots[1].lead' must be a number from 0 to 1.")]
    [InlineData("\"turn\": -0.5", "\"turn\": -1.6", "'mortar.spots[1].turn' must be a number between minus and plus a quarter turn (pi / 2).")]
    [InlineData("\"apart\": 50", "\"apart\": -1", "'mortar.spots[1].apart' must be zero or a positive number.")]
    [InlineData("\"ahead\": 30", "\"ahead\": -1", "'mortar.spots[1].ahead' must be zero or a positive number.")]
    [InlineData("\"turn\": -0.5, ", "", "'mortar.spots[1].apart' needs a 'turn', which says to which side.")]
    [InlineData("\"distance\": 300, \"clearance\": 20", "\"distance\": 0, \"clearance\": 20", "'phases[0].bombard.distance' must be a positive number.")]
    [InlineData("\"distance\": 300, \"clearance\": 20", "\"distance\": 300, \"clearance\": -1", "'phases[0].bombard.clearance' must be zero or a positive number.")]
    [InlineData("\"mortar\": {", "\"unknown\": {", "'mortar' must be an object.")]
    [InlineData("\"bombard\": {", "\"signal\": { \"seconds\": 1, \"aimLine\": 400 }, \"unknown\": {", "'mortar' must be left out: no phase fires it.")]
    [InlineData("\"phases\": [", "\"gun\": { \"range\": 500, \"windUp\": 0.5, \"cooldown\": 2, \"damage\": 5, \"roundSpeed\": 500 }, \"phases\": [ { \"name\": \"gun\", \"standoff\": { \"fireCone\": 0.1, \"keepDistance\": 300, \"clearance\": 10 } },", "only one of 'gun', 'mortar', 'launcher', 'layer', 'thrower' may be given.")]
    public void A_mortar_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Mortar.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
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
    [InlineData("\"range\": 500", "\"range\": 0", "'launcher.range' must be a positive number.")]
    [InlineData("\"windUp\": 0.5", "\"windUp\": 0", "'launcher.windUp' must be a positive number.")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1", "'launcher.cooldown' must be zero or a positive number.")]
    [InlineData("\"damage\": 10", "\"damage\": 0", "'launcher.damage' must be a positive number.")]
    [InlineData("\"blastRadius\": 40", "\"blastRadius\": 0", "'launcher.blastRadius' must be a positive number.")]
    [InlineData("\"speed\": 300", "\"speed\": 0", "'launcher.speed' must be a positive number.")]
    [InlineData("\"turnRate\": 1.5", "\"turnRate\": -1", "'launcher.turnRate' must be zero or a positive number.")]
    [InlineData("\"flightSeconds\": 4", "\"flightSeconds\": 0", "'launcher.flightSeconds' must be a positive number.")]
    [InlineData("\"missileHull\": 5", "\"missileHull\": 0", "'launcher.missileHull' must be a positive number.")]
    [InlineData("\"missileRadius\": 12", "\"missileRadius\": 0", "'launcher.missileRadius' must be a positive number.")]
    [InlineData("\"shots\": 2", "\"shots\": 0", "'launcher.shots' must be a number of at least 1.")]
    [InlineData("\"shotInterval\": 0.25", "\"shotInterval\": 0", "'launcher.shotInterval' must be a positive number.")]
    [InlineData("\"spread\": 1", "\"spread\": 4", "'launcher.spread' must be a number from 0 to 3.")]
    [InlineData("\"distance\": 300, \"lead\"", "\"distance\": 0, \"lead\"", "'phases[0].skirmish.distance' must be a positive number.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 0", "'phases[0].skirmish.lead' must be a number above 0 and below pi.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 3.2", "'phases[0].skirmish.lead' must be a number above 0 and below pi.")]
    [InlineData("\"lead\": 0.5, \"clearance\": 20", "\"lead\": 0.5, \"clearance\": -1", "'phases[0].skirmish.clearance' must be zero or a positive number.")]
    [InlineData("\"turnSeconds\": 0.4", "\"turnSeconds\": -1", "'phases[0].skirmish.turnSeconds' must be zero or a positive number.")]
    [InlineData("\"launcher\": {", "\"unknown\": {", "'launcher' must be an object.")]
    [InlineData("\"skirmish\": {", "\"signal\": { \"seconds\": 1, \"aimLine\": 400 }, \"unknown\": {", "'launcher' must be left out: no phase fires it.")]
    public void A_launcher_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Boat.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_mine_layer_and_its_phase()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Minelayer));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(new LayerParameters(500, 0.5, 2, 10, 40, 30, 1, 8, 20, 5, 12, 4, 2, 0.25), kind.Layer);
        Assert.Equal([new EnemyPhase("mine", Lay: new LayPart(300, 0.5, 20, 44))], kind.Phases);
    }

    [Theory]
    [InlineData("\"range\": 500", "\"range\": 0", "'layer.range' must be a positive number.")]
    [InlineData("\"range\": 500", "\"range\": 500, \"sound\": \"\"", "'layer.sound' must be a text.")]
    [InlineData("\"range\": 500", "\"range\": 500, \"windUpSound\": \"\"", "'layer.windUpSound' must be a text.")]
    [InlineData("\"windUp\": 0.5", "\"windUp\": 0", "'layer.windUp' must be a positive number.")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1", "'layer.cooldown' must be zero or a positive number.")]
    [InlineData("\"damage\": 10", "\"damage\": 0", "'layer.damage' must be a positive number.")]
    [InlineData("\"triggerRadius\": 30", "\"triggerRadius\": 0", "'layer.triggerRadius' must be a positive number.")]
    [InlineData("\"blastRadius\": 40", "\"blastRadius\": 29", "'layer.blastRadius' must be a number of at least 30.")]
    [InlineData("\"armSeconds\": 1", "\"armSeconds\": -1", "'layer.armSeconds' must be zero or a positive number.")]
    [InlineData("\"lifeSeconds\": 8", "\"lifeSeconds\": 1", "'layer.lifeSeconds' must be a number greater than 'armSeconds'.")]
    [InlineData("\"creepSpeed\": 20", "\"creepSpeed\": -1", "'layer.creepSpeed' must be zero or a positive number.")]
    [InlineData("\"mineHull\": 5", "\"mineHull\": 0", "'layer.mineHull' must be a positive number.")]
    [InlineData("\"mineRadius\": 12", "\"mineRadius\": 0", "'layer.mineRadius' must be a positive number.")]
    [InlineData("\"cap\": 4", "\"cap\": 1", "'layer.cap' must be a number of at least 2.")]
    [InlineData("\"shots\": 2", "\"shots\": 0", "'layer.shots' must be a number of at least 1.")]
    [InlineData("\"shotInterval\": 0.25", "\"shotInterval\": 0", "'layer.shotInterval' must be a positive number.")]
    [InlineData("\"distance\": 300, \"lead\"", "\"distance\": 0, \"lead\"", "'phases[0].lay.distance' must be a positive number.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 3.2", "'phases[0].lay.lead' must be a number above 0 and below pi.")]
    [InlineData("\"lead\": 0.5, \"clearance\": 20", "\"lead\": 0.5, \"clearance\": -1", "'phases[0].lay.clearance' must be zero or a positive number.")]
    [InlineData("\"spacing\": 44", "\"spacing\": -1", "'phases[0].lay.spacing' must be zero or a positive number.")]
    [InlineData("\"layer\": {", "\"unknown\": {", "'layer' must be an object.")]
    [InlineData("\"lay\": {", "\"signal\": { \"seconds\": 1, \"aimLine\": 400 }, \"unknown\": {", "'layer' must be left out: no phase fires it.")]
    public void A_mine_layer_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Minelayer.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_thrower_and_its_phase()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Verger));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(new ThrowerParameters(300, 0.5, 0.2, 2, 10, 20, 400, 1, 0.25), kind.Thrower);
        Assert.Equal([new EnemyPhase("branch", Throw: new ThrowPart(200, 80, 0.5, 30, 0.1, 20, Spacing: 45))], kind.Phases);
    }

    [Theory]
    [InlineData("\"range\": 300", "\"range\": 0", "'thrower.range' must be a positive number.")]
    [InlineData("\"range\": 300", "\"range\": 401", "'thrower.range' must be at most 'reach'.")]
    [InlineData("\"range\": 300", "\"range\": 300, \"sound\": \"\"", "'thrower.sound' must be a text.")]
    [InlineData("\"range\": 300", "\"range\": 300, \"windUpSound\": \"\"", "'thrower.windUpSound' must be a text.")]
    [InlineData("\"windUp\": 0.5", "\"windUp\": 0", "'thrower.windUp' must be a positive number.")]
    [InlineData("\"steady\": 0.2", "\"steady\": -1", "'thrower.steady' must be zero or a positive number.")]
    [InlineData("\"steady\": 0.2", "\"steady\": 0.6", "'thrower.steady' must be at most 'windUp'.")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1", "'thrower.cooldown' must be zero or a positive number.")]
    [InlineData("\"damage\": 10", "\"damage\": 0", "'thrower.damage' must be a positive number.")]
    [InlineData("\"radius\": 20", "\"radius\": 0", "'thrower.radius' must be a positive number.")]
    [InlineData("\"reach\": 400", "\"reach\": 0", "'thrower.reach' must be a positive number.")]
    [InlineData("\"outSeconds\": 1", "\"outSeconds\": 0", "'thrower.outSeconds' must be a positive number.")]
    [InlineData("\"hangSeconds\": 0.25", "\"hangSeconds\": -1", "'thrower.hangSeconds' must be zero or a positive number.")]
    [InlineData("\"distance\": 200", "\"distance\": 0", "'phases[0].throw.distance' must be a positive number.")]
    [InlineData("\"nearDistance\": 80", "\"nearDistance\": -1", "'phases[0].throw.nearDistance' must be zero or a positive number.")]
    [InlineData("\"nearDistance\": 80", "\"nearDistance\": 200", "'phases[0].throw.nearDistance' must be below 'distance'.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 3.2", "'phases[0].throw.lead' must be a number above 0 and below pi.")]
    [InlineData("\"slideSpeed\": 30", "\"slideSpeed\": -1", "'phases[0].throw.slideSpeed' must be zero or a positive number.")]
    [InlineData("\"fireCone\": 0.1", "\"fireCone\": 0", "'phases[0].throw.fireCone' must be a positive number.")]
    [InlineData("\"fireCone\": 0.1, \"clearance\": 20", "\"fireCone\": 0.1, \"clearance\": -1", "'phases[0].throw.clearance' must be zero or a positive number.")]
    [InlineData("\"spacing\": 45", "\"spacing\": -1", "'phases[0].throw.spacing' must be zero or a positive number.")]
    [InlineData("\"thrower\": {", "\"unknown\": {", "'thrower' must be an object.")]
    [InlineData("\"throw\": {", "\"signal\": { \"seconds\": 1, \"aimLine\": 400 }, \"unknown\": {", "'thrower' must be left out: no phase fires it.")]
    public void A_thrower_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Verger.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_cloak_and_the_phase_that_strikes_out_of_it()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Stalker));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(new CloakParameters(4, 5, 0.5, 300, "on", "off", new EvadeParameters(0.7, 9, 8)), kind.Cloak);
        Assert.Equal([new EnemyPhase("hunt", Ambush: new AmbushPart(300, 400, 1, 150, 0.5, 0.1, 0.25, 20, 46))], kind.Phases);
    }

    /// <summary>The fighter's top speed is 200 px/s.</summary>
    [Theory]
    [InlineData("\"seconds\": 4", "\"seconds\": 0", "'cloak.seconds' must be a positive number.")]
    [InlineData("\"recover\": 5", "\"recover\": 0", "'cloak.recover' must be a positive number.")]
    [InlineData("\"settle\": 0.5", "\"settle\": -1", "'cloak.settle' must be zero or a positive number.")]
    [InlineData("\"settle\": 0.5", "\"settle\": 4", "'cloak.settle' must be below 'seconds'.")]
    [InlineData("\"speed\": 300", "\"speed\": 199", "'cloak.speed' must be a number of at least 200.")]
    [InlineData("\"sound\": \"on\"", "\"sound\": \"\"", "'cloak.sound' must be a text.")]
    [InlineData("\"offSound\": \"off\"", "\"offSound\": \"\"", "'cloak.offSound' must be a text.")]
    [InlineData("\"distance\": 300", "\"distance\": 0", "'phases[0].ambush.distance' must be a positive number.")]
    [InlineData("\"cloakRange\": 400", "\"cloakRange\": 300", "'phases[0].ambush.cloakRange' must be above 'distance'.")]
    [InlineData("\"stalkSeconds\": 1", "\"stalkSeconds\": -1", "'phases[0].ambush.stalkSeconds' must be zero or a positive number.")]
    [InlineData("\"strikeDistance\": 150", "\"strikeDistance\": 0", "'phases[0].ambush.strikeDistance' must be a positive number.")]
    [InlineData("\"missileReaction\": 0.7", "\"missileReaction\": -1", "'cloak.evade.missileReaction' must be zero or a positive number.")]
    [InlineData("\"hullLost\": 9", "\"hullLost\": 0", "'cloak.evade.hullLost' must be a positive number.")]
    [InlineData("\"cooldown\": 8", "\"cooldown\": 0", "'cloak.evade.cooldown' must be a positive number.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 3.2", "'phases[0].ambush.lead' must be a number above 0 and below pi.")]
    [InlineData("\"fireCone\": 0.1", "\"fireCone\": 0", "'phases[0].ambush.fireCone' must be a positive number.")]
    [InlineData("\"steady\": 0.25", "\"steady\": -1", "'phases[0].ambush.steady' must be zero or a positive number.")]
    [InlineData("\"steady\": 0.25, \"clearance\": 20", "\"steady\": 0.25, \"clearance\": -1", "'phases[0].ambush.clearance' must be zero or a positive number.")]
    [InlineData("\"spacing\": 46", "\"spacing\": -1", "'phases[0].ambush.spacing' must be zero or a positive number.")]
    [InlineData("\"cloak\": {", "\"unknown\": {", "'cloak' must be an object.")]
    [InlineData(FighterGun, "", "'gun' must be an object.")]
    public void A_cloak_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Stalker.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
    }

    [Fact]
    public void The_enemy_data_reads_a_teleport_and_the_aimed_shot_after_it()
    {
        var catalog = EnemyCatalog.Parse(Enemies(Marksman));

        var kind = Assert.IsType<EnemyKind>(catalog.Value?.Find("fighter"));
        Assert.Equal(
            [
                new EnemyPhase("jump", Teleport: new TeleportPart(300, 3, 0.8, 100, 0.5, 20, 200, 3, 0.25, new TeleportEvadeParameters(0.7, 0.6, 9), "mark", "land"), OnSuccess: "shot"),
                new EnemyPhase("shot", Snipe: new SnipePart(0.1, 0.25, 2), OnSuccess: "jump", OnMiss: "jump"),
            ],
            kind.Phases);
    }

    [Theory]
    [InlineData("\"distance\": 300", "\"distance\": 0", "'phases[0].teleport.distance' must be a positive number.")]
    [InlineData("\"recharge\": 3", "\"recharge\": 0", "'phases[0].teleport.recharge' must be a positive number.")]
    [InlineData("\"markSeconds\": 0.8", "\"markSeconds\": 0", "'phases[0].teleport.markSeconds' must be a positive number.")]
    [InlineData("\"shipRoom\": 100", "\"shipRoom\": 0", "'phases[0].teleport.shipRoom' must be a positive number.")]
    [InlineData("\"shipRoom\": 100", "\"shipRoom\": 300", "'phases[0].teleport.shipRoom' must be below 'distance'.")]
    [InlineData("\"lead\": 0.5", "\"lead\": 0", "'phases[0].teleport.lead' must be a number above 0 and below pi.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'phases[0].teleport.clearance' must be zero or a positive number.")]
    [InlineData("\"verticalDistance\": 200", "\"verticalDistance\": 0", "'phases[0].teleport.verticalDistance' must be a positive number.")]
    [InlineData("\"verticalDistance\": 200", "\"verticalDistance\": 100", "'phases[0].teleport.shipRoom' must be below 'verticalDistance'.")]
    [InlineData("\"series\": 3", "\"series\": 0", "'phases[0].teleport.series' must be a number of at least 1.")]
    [InlineData("\"quickRecharge\": 0.25", "\"quickRecharge\": -1", "'phases[0].teleport.quickRecharge' must be zero or a positive number.")]
    [InlineData("\"missileReaction\": 0.7", "\"missileReaction\": -1", "'phases[0].teleport.evade.missileReaction' must be zero or a positive number.")]
    [InlineData("\"markSeconds\": 0.6", "\"markSeconds\": 0", "'phases[0].teleport.evade.markSeconds' must be a positive number.")]
    [InlineData("\"cooldown\": 9", "\"cooldown\": 0", "'phases[0].teleport.evade.cooldown' must be a positive number.")]
    [InlineData("\"sound\": \"mark\"", "\"sound\": \"\"", "'phases[0].teleport.sound' must be a text.")]
    [InlineData("\"jumpSound\": \"land\"", "\"jumpSound\": \"\"", "'phases[0].teleport.jumpSound' must be a text.")]
    [InlineData("\"fireCone\": 0.1", "\"fireCone\": 0", "'phases[1].snipe.fireCone' must be a positive number.")]
    [InlineData("\"steady\": 0.25", "\"steady\": -1", "'phases[1].snipe.steady' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 2", "\"maxSeconds\": 0", "'phases[1].snipe.maxSeconds' must be a positive number.")]
    [InlineData(FighterGun, "", "'gun' must be an object.")]
    public void A_teleport_or_an_aimed_shot_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        // The fighter's own phases, further on, hold some of the same values.
        var place = Marksman.IndexOf(good, StringComparison.Ordinal);

        var catalog = EnemyCatalog.Parse(Enemies(string.Concat(Marksman.AsSpan(0, place), bad, Marksman.AsSpan(place + good.Length))));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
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
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": []", "'phases[0].mend.kinds' must be a list of at least one enemy id.")]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": null", "'phases[0].mend.kinds' must be a list of at least one enemy id.")]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": [ \"fighter\", null ]", "'phases[0].mend.kinds[1]' must be a text.")]
    [InlineData("\"kinds\": [ \"fighter\" ]", "\"kinds\": [ \"ghost\" ]", "it mends 'ghost', which is not an enemy with a 'repair' object.")]
    [InlineData("\"range\": 200", "\"range\": 0", "'phases[0].mend.range' must be a positive number.")]
    [InlineData("\"range\": 200", "\"range\": 60", "'phases[0].mend.range' must be above 'distance'.")]
    [InlineData("\"distance\": 60", "\"distance\": 0", "'phases[0].mend.distance' must be a positive number.")]
    [InlineData("\"delay\": 1", "\"delay\": -1", "'phases[0].mend.delay' must be zero or a positive number.")]
    [InlineData("\"perSecond\": 10", "\"perSecond\": 0", "'phases[0].mend.perSecond' must be a positive number.")]
    [InlineData("\"clearance\": 20", "\"clearance\": -1", "'phases[0].mend.clearance' must be zero or a positive number.")]
    [InlineData("\"maxSeconds\": 5", "\"maxSeconds\": 0", "'phases[0].mend.maxSeconds' must be a positive number.")]
    [InlineData("\"repair\": {", "\"unknown\": {", "'repair' must be an object.")]
    [InlineData("\"perSecond\": 0", "\"perSecond\": -1", "'repair.perSecond' must be zero or a positive number.")]
    public void A_mender_with_a_bad_value_is_refused_with_its_name(string good, string bad, string message)
    {
        var catalog = EnemyCatalog.Parse(Enemies(Mender.Replace(good, bad)));

        Assert.Equal($"Enemy file fighter.json: {message}", catalog.Error);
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
    public void An_enemy_file_not_named_by_its_enemys_id_is_refused()
    {
        var catalog = EnemyCatalog.Parse([new DataFile("fighter.json", Fighter), new DataFile("fihgter.json", Fighter)]);

        Assert.Equal("Enemy file fihgter.json: 'id' is 'fighter', so the file must be named fighter.json.", catalog.Error);
    }

    [Fact]
    public void An_empty_enemy_folder_is_refused()
    {
        Assert.Equal("Enemy data: there is no enemy file.", EnemyCatalog.Parse([]).Error);
    }

    /// <summary>A folder lists its files in no fixed order; the kinds come in the same order on every machine.</summary>
    [Theory]
    [InlineData("a", "b-2", "b")]
    [InlineData("b", "b-2", "a")]
    [InlineData("b-2", "a", "b")]
    public void The_enemies_are_in_the_order_of_their_files_names_however_the_folder_lists_them(string first, string second, string third)
    {
        string[] ids = [first, second, third];

        var catalog = EnemyCatalog.Parse([.. ids.Select(id => new DataFile($"{id}.json", Fighter.Replace("\"id\": \"fighter\"", $"\"id\": \"{id}\"")))]);

        Assert.True(catalog.IsSuccess, catalog.Error);
        Assert.Equal(["a", "b-2", "b"], catalog.Value!.Enemies.Select(kind => kind.Id));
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
    [InlineData("""{ "id": "a", "name": "A" }""", "'fights[0]' must have a target: practice drones ('drones': true, with drones in arena data), 'enemies', 'random' or 'custom'.")]
    [InlineData("""{ "id": "a", "name": "A", "drones": true }, { "id": "a", "name": "B", "drones": true }""", "The id 'a' is used by more than one fight.")]
    public void A_fight_list_with_a_bad_fight_is_refused_with_its_name(string entries, string message)
    {
        var list = FightList.Parse(Fights(entries), Arena, TestEnemies.Catalog);

        Assert.Equal($"Fight data: {message}", list.Error);
    }
}

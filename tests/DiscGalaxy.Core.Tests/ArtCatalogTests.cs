using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ArtCatalogTests
{
    private const string Colors = """
        {
          "playerShot": { "glow": [1, 0.5, 0.2], "core": [2.5, 2, 1] },
          "hostileShot": { "glow": [1, 0, 0], "core": [3, 1, 1] },
          "missileShot": { "glow": [1, 0, 1], "core": [2, 1, 2] },
          "repair": [0.5, 1, 0.4]
        }
        """;

    private const string Mortar = """
        {
          "mark": {
            "fill": 0.1, "ringStrengthAtStart": 0.5, "ringStrengthAtBurst": 1, "ringWidthAtStart": 1, "ringWidthAtBurst": 2,
            "growingFill": 0.3, "growingRingStrength": 0.8, "growingRingWidth": 2
          },
          "shell": { "radius": 6, "arcGrowth": 1.2, "glowReach": 2.4, "glowStrength": 0.4, "body": [0.2, 0.1, 0.1] }
        }
        """;

    private const string MendLink = """
        {
          "line": { "glowWidth": 12, "glowStrength": 0.2, "coreWidth": 3, "coreStrength": 0.9 },
          "beads": { "gap": 50, "speed": 200, "radius": 4, "glowReach": 2.5, "glowStrength": 0.6 },
          "source": { "radius": 6, "glowRadius": 20, "glowStrength": 0.7, "ringRadius": 11, "ringWidth": 2 }
        }
        """;

    private const string HostileMine = """
        {
          "radius": 10, "spikeLength": 6, "body": [0.2, 0.1, 0.1], "glowReach": 2.5, "glowStrength": 0.5, "fill": 0.1,
          "ringWidth": 2, "ringStrengthArming": 0.2, "ringStrengthArmed": 0.4, "ringStrengthBlink": 0.9
        }
        """;

    private const string HostileBranch = """
        {
          "turnsPerSecond": 2, "coreWidth": 5, "glowWidth": 18, "glowStrength": 0.4, "trailStrength": 0.3, "fill": 0.1,
          "rimWidth": 1.5, "rimStrength": 0.6, "heldStrength": 0.5
        }
        """;

    private const string Cloak = """
        {
          "color": [0.5, 0.8, 1], "tint": 0.1, "blur": 2, "bend": 3, "bendLength": 40, "bendSpeed": 0.5, "edge": 6,
          "flashStrength": 0.9, "flashWidth": 2.5, "flashSeconds": 0.4
        }
        """;

    private const string Teleport = """
        {
          "color": [0.6, 0.8, 1.3], "fill": 0.1, "ringWidth": 2, "ringStrengthAtStart": 0.3, "ringStrengthAtLanding": 0.9,
          "closingReach": 3, "closingWidth": 2.5, "closingStrength": 0.8, "flashReach": 2.2, "flashStrength": 0.7, "flashSeconds": 0.4
        }
        """;

    private const string HullBar = """
        {
          "target": [1, 0.4, 0.5], "player": [0.4, 1, 0.7], "playerLow": [1, 0.3, 0.2], "strength": 0.6, "lostStrength": 0.4, "backing": 0.5,
          "width": 1.5, "maxLength": 90, "height": 3, "gap": 10
        }
        """;

    private const string Zoom = """{ "levels": [1, 0.8], "rate": 12 }""";

    private const string Debris = """{ "shade": [0.7, 0.6, 0.5] }""";

    private const string Planet = """{ "tint": [0.8, 1, 1.2], "haze": [0.3, 0.6, 1], "hazeWidth": 80, "hazeStrength": 0.4, "surfaces": [{ "sprite": "planet-ice", "dust": [0.6, 0.5, 0.4] }, { "sprite": "planet-sand", "dust": [0.9, 0.5, 0.2] }] }""";

    private const string Star = """{ "core": [2, 1.8, 1], "edge": [1.5, 0.8, 0.2], "grain": 50, "churn": 0.2, "contrast": 0.7, "corona": 0.8, "heat": [1, 0.4, 0.1], "heatStrength": 0.6, "rimStrength": 0.05, "rimLine": 0.3, "rimWidth": 4, "flame": [2.5, 1.5, 0.5] }""";

    [Fact]
    public void Valid_files_parse_in_any_order()
    {
        var parsed = ArtCatalog.Parse([new DataFile("star.json", Star), new DataFile("planet.json", Planet), new DataFile("debris.json", Debris), new DataFile("zoom.json", Zoom), new DataFile("hull-bar.json", HullBar), new DataFile("teleport.json", Teleport), new DataFile("cloak.json", Cloak), new DataFile("hostile-branch.json", HostileBranch), new DataFile("mortar.json", Mortar), new DataFile("hostile-mine.json", HostileMine), new DataFile("mend-link.json", MendLink), new DataFile("colors.json", Colors)]);

        Assert.True(parsed.IsSuccess, parsed.Error);
        Assert.Equal([1, 0.5, 0.2], parsed.Value!.Colors.PlayerShot.Glow);
        Assert.Equal([3, 1, 1], parsed.Value.Colors.HostileShot.Core);
        Assert.Equal([1, 0, 1], parsed.Value.Colors.MissileShot.Glow);
        Assert.Equal(new MortarMarkLook(0.1, 0.5, 1, 1, 2, 0.3, 0.8, 2), parsed.Value.Mortar.Mark);
        Assert.Equal(6, parsed.Value.Mortar.Shell.Radius);
        Assert.Equal([0.2, 0.1, 0.1], parsed.Value.Mortar.Shell.Body);
        Assert.Equal([0.5, 1, 0.4], parsed.Value.Colors.Repair);
        Assert.Equal(new MendLineLook(12, 0.2, 3, 0.9), parsed.Value.MendLink.Line);
        Assert.Equal(new MendBeadsLook(50, 200, 4, 2.5, 0.6), parsed.Value.MendLink.Beads);
        Assert.Equal(new MendSourceLook(6, 20, 0.7, 11, 2), parsed.Value.MendLink.Source);
        var mine = parsed.Value.HostileMine;
        Assert.Equal([0.2, 0.1, 0.1], mine.Body);
        Assert.Equal(new HostileMineLook(10, 6, mine.Body, 2.5, 0.5, 0.1, 2, 0.2, 0.4, 0.9), mine);
        Assert.Equal(new HostileBranchLook(2, 5, 18, 0.4, 0.3, 0.1, 1.5, 0.6, 0.5), parsed.Value.HostileBranch);
        var cloak = parsed.Value.Cloak;
        Assert.Equal([0.5, 0.8, 1], cloak.Color);
        Assert.Equal(new CloakLook(cloak.Color, 0.1, 2, 3, 40, 0.5, 6, 0.9, 2.5, 0.4), cloak);
        var teleport = parsed.Value.Teleport;
        Assert.Equal([0.6, 0.8, 1.3], teleport.Color);
        Assert.Equal(new TeleportLook(teleport.Color, 0.1, 2, 0.3, 0.9, 3, 2.5, 0.8, 2.2, 0.7, 0.4), teleport);
        var hullBar = parsed.Value.HullBar;
        Assert.Equal([1, 0.4, 0.5], hullBar.Target);
        Assert.Equal([0.4, 1, 0.7], hullBar.Player);
        Assert.Equal([1, 0.3, 0.2], hullBar.PlayerLow);
        Assert.Equal(new HullBarLook(hullBar.Target, hullBar.Player, hullBar.PlayerLow, 0.6, 0.4, 0.5, 1.5, 90, 3, 10), hullBar);
        Assert.Equal([1, 0.8], parsed.Value.Zoom.Levels);
        Assert.Equal(12, parsed.Value.Zoom.Rate);
        Assert.Equal([0.7, 0.6, 0.5], parsed.Value.Debris.Shade);
        var planet = parsed.Value.Planet;
        Assert.Equal([0.8, 1, 1.2], planet.Tint);
        Assert.Equal([0.3, 0.6, 1], planet.Haze);
        Assert.Equal(new PlanetLook(planet.Tint, planet.Haze, 80, 0.4, planet.Surfaces), planet);
        Assert.Equal([0.6, 0.5, 0.4], planet.SurfaceAt(0).Dust);
        Assert.Equal(["planet-ice", "planet-sand", "planet-ice"], Enumerable.Range(0, 3).Select(number => planet.SurfaceAt(number).Sprite));
        var star = parsed.Value.Star;
        Assert.Equal([2, 1.8, 1], star.Core);
        Assert.Equal([1.5, 0.8, 0.2], star.Edge);
        Assert.Equal([1, 0.4, 0.1], star.Heat);
        Assert.Equal(new StarLook(star.Core, star.Edge, 50, 0.2, 0.7, 0.8, star.Heat, 0.6, 0.05, 0.3, 4, star.Flame), star);
        Assert.Equal([2.5, 1.5, 0.5], star.Flame);
    }

    [Fact]
    public void The_game_art_files_parse()
    {
        var parsed = ArtCatalog.Parse(GameDataFiles.Folder("art"));

        Assert.True(parsed.IsSuccess, parsed.Error);
    }

    [Theory]
    [InlineData("\"fill\": 0.1", "\"fill\": 1.5", "'mark.fill' must be a number from 0 to 1")]
    [InlineData("\"fill\": 0.1,", "", "fill")]
    [InlineData("\"fill\": 0.1", "\"fill\": \"red\"", "$.mark.fill")]
    [InlineData("\"ringStrengthAtStart\": 0.5", "\"ringStrengthAtStart\": -1", "'mark.ringStrengthAtStart' must be a number from 0 to 1")]
    [InlineData("\"ringStrengthAtBurst\": 1", "\"ringStrengthAtBurst\": 2", "'mark.ringStrengthAtBurst' must be a number from 0 to 1")]
    [InlineData("\"ringWidthAtStart\": 1", "\"ringWidthAtStart\": 0", "'mark.ringWidthAtStart' must be a positive number")]
    [InlineData("\"ringWidthAtBurst\": 2", "\"ringWidthAtBurst\": 0", "'mark.ringWidthAtBurst' must be a positive number")]
    [InlineData("\"growingFill\": 0.3", "\"growingFill\": 3", "'mark.growingFill' must be a number from 0 to 1")]
    [InlineData("\"growingRingStrength\": 0.8", "\"growingRingStrength\": 8", "'mark.growingRingStrength' must be a number from 0 to 1")]
    [InlineData("\"growingRingWidth\": 2", "\"growingRingWidth\": -2", "'mark.growingRingWidth' must be a positive number")]
    [InlineData("\"radius\": 6", "\"radius\": 0", "'shell.radius' must be a positive number")]
    [InlineData("\"arcGrowth\": 1.2", "\"arcGrowth\": -1", "'shell.arcGrowth' must be zero or a positive number")]
    [InlineData("\"glowReach\": 2.4", "\"glowReach\": 0", "'shell.glowReach' must be a positive number")]
    [InlineData("\"glowStrength\": 0.4", "\"glowStrength\": 4", "'shell.glowStrength' must be a number from 0 to 1")]
    [InlineData("[0.2, 0.1, 0.1]", "[0.2, 0.1]", "'shell.body' must be a color")]
    [InlineData("[0.2, 0.1, 0.1]", "[0.2, 0.1, -0.1]", "'shell.body' must be a color")]
    [InlineData("[0.2, 0.1, 0.1]", "null", "'shell.body' must be a color")]
    [InlineData(Mortar, "{ \"mark\": null, \"shell\": null }", "'mark' must be an object")]
    [InlineData(Mortar, "{", "is not valid JSON")]
    [InlineData(Mortar, "null", "is empty")]
    public void A_bad_value_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Changed(Mortar, good, bad)), new DataFile("mend-link.json", MendLink)], "mortar.json", expected);
    }

    [Theory]
    [InlineData("\"glowWidth\": 12", "\"glowWidth\": 0", "'line.glowWidth' must be a positive number")]
    [InlineData("\"glowStrength\": 0.2", "\"glowStrength\": 2", "'line.glowStrength' must be a number from 0 to 1")]
    [InlineData("\"coreWidth\": 3", "\"coreWidth\": -3", "'line.coreWidth' must be a positive number")]
    [InlineData("\"coreStrength\": 0.9", "\"coreStrength\": 9", "'line.coreStrength' must be a number from 0 to 1")]
    [InlineData("\"gap\": 50", "\"gap\": 0.001", "'beads.gap' must be a number of at least 5")]
    [InlineData("\"speed\": 200", "\"speed\": -200", "'beads.speed' must be zero or a positive number")]
    [InlineData("\"radius\": 4", "\"radius\": 0", "'beads.radius' must be a positive number")]
    [InlineData("\"glowReach\": 2.5", "\"glowReach\": 0", "'beads.glowReach' must be a positive number")]
    [InlineData("\"glowStrength\": 0.6", "\"glowStrength\": 6", "'beads.glowStrength' must be a number from 0 to 1")]
    [InlineData("\"radius\": 6", "\"radius\": 0", "'source.radius' must be a positive number")]
    [InlineData("\"glowRadius\": 20", "\"glowRadius\": 0", "'source.glowRadius' must be a positive number")]
    [InlineData("\"glowStrength\": 0.7", "\"glowStrength\": 7", "'source.glowStrength' must be a number from 0 to 1")]
    [InlineData("\"ringRadius\": 11", "\"ringRadius\": 0", "'source.ringRadius' must be a positive number")]
    [InlineData("\"ringWidth\": 2", "\"ringWidth\": 0", "'source.ringWidth' must be a positive number")]
    [InlineData(MendLink, "{ \"line\": null, \"beads\": null, \"source\": null }", "'line' must be an object")]
    public void A_bad_value_of_the_menders_link_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", Changed(MendLink, good, bad))], "mend-link.json", expected);
    }

    [Theory]
    [InlineData("\"radius\": 10", "\"radius\": 0", "'radius' must be a positive number")]
    [InlineData("\"spikeLength\": 6", "\"spikeLength\": -6", "'spikeLength' must be zero or a positive number")]
    [InlineData("[0.2, 0.1, 0.1]", "[0.2]", "'body' must be a color")]
    [InlineData("\"glowReach\": 2.5", "\"glowReach\": 0", "'glowReach' must be a positive number")]
    [InlineData("\"glowStrength\": 0.5", "\"glowStrength\": 5", "'glowStrength' must be a number from 0 to 1")]
    [InlineData("\"fill\": 0.1", "\"fill\": -1", "'fill' must be a number from 0 to 1")]
    [InlineData("\"ringWidth\": 2", "\"ringWidth\": 0", "'ringWidth' must be a positive number")]
    [InlineData("\"ringStrengthArming\": 0.2", "\"ringStrengthArming\": 2", "'ringStrengthArming' must be a number from 0 to 1")]
    [InlineData("\"ringStrengthArmed\": 0.4", "\"ringStrengthArmed\": 4", "'ringStrengthArmed' must be a number from 0 to 1")]
    [InlineData("\"ringStrengthBlink\": 0.9", "\"ringStrengthBlink\": 9", "'ringStrengthBlink' must be a number from 0 to 1")]
    public void A_bad_value_of_a_hostile_mine_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", Changed(HostileMine, good, bad))], "hostile-mine.json", expected);
    }

    [Theory]
    [InlineData("\"turnsPerSecond\": 2", "\"turnsPerSecond\": -2", "'turnsPerSecond' must be zero or a positive number")]
    [InlineData("\"coreWidth\": 5", "\"coreWidth\": 0", "'coreWidth' must be a positive number")]
    [InlineData("\"glowWidth\": 18", "\"glowWidth\": 0", "'glowWidth' must be a positive number")]
    [InlineData("\"glowStrength\": 0.4", "\"glowStrength\": 4", "'glowStrength' must be a number from 0 to 1")]
    [InlineData("\"trailStrength\": 0.3", "\"trailStrength\": 3", "'trailStrength' must be a number from 0 to 1")]
    [InlineData("\"fill\": 0.1", "\"fill\": -1", "'fill' must be a number from 0 to 1")]
    [InlineData("\"rimWidth\": 1.5", "\"rimWidth\": 0", "'rimWidth' must be a positive number")]
    [InlineData("\"rimStrength\": 0.6", "\"rimStrength\": 6", "'rimStrength' must be a number from 0 to 1")]
    [InlineData("\"heldStrength\": 0.5", "\"heldStrength\": 2", "'heldStrength' must be a number from 0 to 1")]
    public void A_bad_value_of_a_hostile_branch_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", Changed(HostileBranch, good, bad))], "hostile-branch.json", expected);
    }

    [Theory]
    [InlineData("[0.5, 0.8, 1]", "[0.5, 0.8]", "'color' must be a color")]
    [InlineData("\"tint\": 0.1", "\"tint\": 2", "'tint' must be a number from 0 to 1")]
    [InlineData("\"blur\": 2", "\"blur\": -1", "'blur' must be zero or a positive number")]
    [InlineData("\"bend\": 3", "\"bend\": -1", "'bend' must be zero or a positive number")]
    [InlineData("\"bendLength\": 40", "\"bendLength\": 0", "'bendLength' must be a positive number")]
    [InlineData("\"bendSpeed\": 0.5", "\"bendSpeed\": -1", "'bendSpeed' must be zero or a positive number")]
    [InlineData("\"edge\": 6", "\"edge\": -1", "'edge' must be zero or a positive number")]
    [InlineData("\"flashWidth\": 2.5", "\"flashWidth\": 0", "'flashWidth' must be a positive number")]
    [InlineData("\"flashStrength\": 0.9", "\"flashStrength\": 9", "'flashStrength' must be a number from 0 to 1")]
    [InlineData("\"flashSeconds\": 0.4", "\"flashSeconds\": 0", "'flashSeconds' must be a positive number")]
    public void A_bad_value_of_a_cloak_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Changed(Cloak, good, bad))], "cloak.json", expected);
    }

    [Theory]
    [InlineData("[0.6, 0.8, 1.3]", "[0.6, 0.8]", "'color' must be a color")]
    [InlineData("\"fill\": 0.1", "\"fill\": 2", "'fill' must be a number from 0 to 1")]
    [InlineData("\"ringWidth\": 2", "\"ringWidth\": 0", "'ringWidth' must be a positive number")]
    [InlineData("\"ringStrengthAtStart\": 0.3", "\"ringStrengthAtStart\": 2", "'ringStrengthAtStart' must be a number from 0 to 1")]
    [InlineData("\"ringStrengthAtLanding\": 0.9", "\"ringStrengthAtLanding\": -1", "'ringStrengthAtLanding' must be a number from 0 to 1")]
    [InlineData("\"closingReach\": 3", "\"closingReach\": 0.5", "'closingReach' must be a number of at least 1")]
    [InlineData("\"closingWidth\": 2.5", "\"closingWidth\": 0", "'closingWidth' must be a positive number")]
    [InlineData("\"closingStrength\": 0.8", "\"closingStrength\": 8", "'closingStrength' must be a number from 0 to 1")]
    [InlineData("\"flashReach\": 2.2", "\"flashReach\": 0", "'flashReach' must be a positive number")]
    [InlineData("\"flashStrength\": 0.7", "\"flashStrength\": 7", "'flashStrength' must be a number from 0 to 1")]
    [InlineData("\"flashSeconds\": 0.4", "\"flashSeconds\": 0", "'flashSeconds' must be a positive number")]
    public void A_bad_value_of_a_teleport_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Cloak), new DataFile("teleport.json", Changed(Teleport, good, bad))], "teleport.json", expected);
    }

    [Theory]
    [InlineData("[1, 0.4, 0.5]", "[1, 0.4]", "'target' must be a color")]
    [InlineData("[0.4, 1, 0.7]", "null", "'player' must be a color")]
    [InlineData("[1, 0.3, 0.2]", "[]", "'playerLow' must be a color")]
    [InlineData("\"strength\": 0.6", "\"strength\": 6", "'strength' must be a number from 0 to 1")]
    [InlineData("\"lostStrength\": 0.4", "\"lostStrength\": -1", "'lostStrength' must be a number from 0 to 1")]
    [InlineData("\"backing\": 0.5", "\"backing\": 5", "'backing' must be a number from 0 to 1")]
    [InlineData("\"width\": 1.5", "\"width\": 0", "'width' must be a positive number")]
    [InlineData("\"maxLength\": 90", "\"maxLength\": 0", "'maxLength' must be a positive number")]
    [InlineData("\"height\": 3", "\"height\": 0", "'height' must be a positive number")]
    [InlineData("\"gap\": 10", "\"gap\": -1", "'gap' must be zero or a positive number")]
    public void A_bad_value_of_the_hull_bars_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Cloak), new DataFile("teleport.json", Teleport), new DataFile("hull-bar.json", Changed(HullBar, good, bad))], "hull-bar.json", expected);
    }

    [Theory]
    [InlineData("[1, 0.8]", "[]", "'levels' must be a list of at least one number")]
    [InlineData("[1, 0.8]", "null", "'levels' must be a list of at least one number")]
    [InlineData("[1, 0.8]", "[1, 0]", "'levels[1]' must be a positive number")]
    [InlineData("[1, 0.8]", "[1, 1]", "'levels[1]' must be smaller than the level before it")]
    [InlineData("\"rate\": 12", "\"rate\": 0", "'rate' must be a positive number")]
    public void A_bad_value_of_the_zoom_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Cloak), new DataFile("teleport.json", Teleport), new DataFile("hull-bar.json", HullBar), new DataFile("zoom.json", Changed(Zoom, good, bad))], "zoom.json", expected);
    }

    [Fact]
    public void A_bad_shade_of_the_debris_is_refused_naming_the_file_and_the_value()
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Cloak), new DataFile("teleport.json", Teleport), new DataFile("hull-bar.json", HullBar), new DataFile("zoom.json", Zoom), new DataFile("debris.json", Changed(Debris, "[0.7, 0.6, 0.5]", "[0.7]"))], "debris.json", "'shade' must be a color");
    }

    [Theory]
    [InlineData("[0.8, 1, 1.2]", "[0.8]", "'tint' must be a color")]
    [InlineData("[0.3, 0.6, 1]", "null", "'haze' must be a color")]
    [InlineData("\"hazeWidth\": 80", "\"hazeWidth\": 0", "'hazeWidth' must be a positive number")]
    [InlineData("\"hazeStrength\": 0.4", "\"hazeStrength\": 4", "'hazeStrength' must be a number from 0 to 1")]
    [InlineData("[0.6, 0.5, 0.4]", "[0.6]", "'surfaces[0].dust' must be a color")]
    [InlineData("\"planet-sand\"", "\"\"", "'surfaces[1].sprite' must be a text")]
    [InlineData("\"surfaces\": [", "\"surfaces\": [], \"unused\": [", "'surfaces' must be a list of at least one surface")]
    public void A_bad_value_of_the_planet_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Cloak), new DataFile("teleport.json", Teleport), new DataFile("hull-bar.json", HullBar), new DataFile("zoom.json", Zoom), new DataFile("debris.json", Debris), new DataFile("planet.json", Changed(Planet, good, bad))], "planet.json", expected);
    }

    [Theory]
    [InlineData("[2, 1.8, 1]", "[2]", "'core' must be a color")]
    [InlineData("[1.5, 0.8, 0.2]", "null", "'edge' must be a color")]
    [InlineData("[1, 0.4, 0.1]", "[]", "'heat' must be a color")]
    [InlineData("\"heatStrength\": 0.6", "\"heatStrength\": 6", "'heatStrength' must be a number from 0 to 1")]
    [InlineData("\"rimStrength\": 0.05", "\"rimStrength\": -1", "'rimStrength' must be a number from 0 to 1")]
    [InlineData("\"rimLine\": 0.3", "\"rimLine\": 3", "'rimLine' must be a number from 0 to 1")]
    [InlineData("\"rimWidth\": 4", "\"rimWidth\": 0", "'rimWidth' must be a positive number")]
    [InlineData("\"grain\": 50", "\"grain\": 0", "'grain' must be a positive number")]
    [InlineData("\"churn\": 0.2", "\"churn\": -1", "'churn' must be zero or a positive number")]
    [InlineData("\"contrast\": 0.7", "\"contrast\": 7", "'contrast' must be a number from 0 to 1")]
    [InlineData("\"corona\": 0.8", "\"corona\": 8", "'corona' must be a number from 0 to 1")]
    [InlineData("[2.5, 1.5, 0.5]", "null", "'flame' must be a color")]
    public void A_bad_value_of_the_star_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink), new DataFile("hostile-mine.json", HostileMine), new DataFile("hostile-branch.json", HostileBranch), new DataFile("cloak.json", Cloak), new DataFile("teleport.json", Teleport), new DataFile("hull-bar.json", HullBar), new DataFile("zoom.json", Zoom), new DataFile("debris.json", Debris), new DataFile("planet.json", Planet), new DataFile("star.json", Changed(Star, good, bad))], "star.json", expected);
    }

    [Theory]
    [InlineData("[1, 0.5, 0.2]", "[1, 0.5, 0.2, 1]", "'playerShot.glow' must be a color")]
    [InlineData("[3, 1, 1]", "[]", "'hostileShot.core' must be a color")]
    [InlineData("{ \"glow\": [1, 0, 1], \"core\": [2, 1, 2] }", "null", "'missileShot' must be an object")]
    [InlineData("[0.5, 1, 0.4]", "[0.5, 1]", "'repair' must be a color")]
    public void A_bad_shared_color_is_refused_naming_the_file_and_the_value(string good, string bad, string expected)
    {
        AssertRefused([new DataFile("colors.json", Changed(Colors, good, bad)), new DataFile("mortar.json", Mortar), new DataFile("mend-link.json", MendLink)], "colors.json", expected);
    }

    [Fact]
    public void A_missing_file_is_refused_by_name()
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mend-link.json", MendLink)], "mortar.json", "is missing");
    }

    [Fact]
    public void A_file_that_no_effect_reads_is_refused_by_name()
    {
        AssertRefused([new DataFile("colors.json", Colors), new DataFile("mortar.json", Mortar), new DataFile("morter.json", Mortar)], "morter.json", "no effect reads it");
    }

    private static string Changed(string json, string good, string bad)
    {
        Assert.Contains(good, json);
        return json.Replace(good, bad);
    }

    private static void AssertRefused(IReadOnlyList<DataFile> files, string file, string expected)
    {
        var parsed = ArtCatalog.Parse(files);

        Assert.False(parsed.IsSuccess);
        Assert.Contains($"Art file {file}", parsed.Error);
        Assert.Contains(expected, parsed.Error);
    }
}

using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ArenaLayoutTests
{
    private const string ValidJson = """
        {
          "id": "test-field",
          "name": "Test field",
          "radius": 2000,
          "bounce": 0.4,
          "droneKnock": { "mass": 0.5, "recovery": 3 },
          "pickups": {
            "radius": 25,
            "energy": { "amount": 40, "respawn": 15 },
            "repair": { "amount": 20, "respawn": 30 },
            "spots": [
              { "kind": "energy", "x": 700, "y": 600 },
              { "kind": "repair", "x": -700, "y": -600 }
            ]
          },
          "portal": { "x": 0, "y": 1500, "radius": 60, "opensAfter": 30, "charge": 2 },
          "asteroids": [
            { "x": 500, "y": -300, "radius": 80 },
            { "x": -900, "y": 100, "radius": 120 }
          ],
          "loose": { "radius": 15, "mass": 0.2, "drag": 1, "maxSpeed": 600, "spin": 4, "hitPush": 8, "blastPush": 200, "branchPush": 0.5 },
          "debris": [
            { "kind": "lump", "x": -600, "y": 900, "angle": 90 },
            { "kind": "lump", "x": 600, "y": -900, "scale": 1.6 },
            { "kind": "beam", "x": 100, "y": 1100, "angle": 90, "scale": 2 }
          ],
          "drones": [
            { "x": 300, "y": 300, "radius": 15, "hull": 20 },
            { "x": -300, "y": -300, "radius": 15, "hull": 20, "patrol": { "x": 0, "y": -400, "speed": 100 } },
            { "x": -300, "y": 400, "radius": 20, "hull": 50, "gun": { "range": 600, "windUp": 1, "cooldown": 2, "damage": 15, "roundSpeed": 500 } }
          ]
        }
        """;

    private const string PlanetJson = """
        "planet": {
            "x": 900, "y": 900, "radius": 200,
            "gravity": { "surface": 150, "reach": 1000, "fallDrag": 2, "boostFade": 40 },
            "impact": { "freeSpeed": 120, "damagePerSpeed": 0.05 }
          },
        """;

    private static readonly string WithPlanet = ValidJson.Replace("\"asteroids\": [", $"{PlanetJson}\n  \"asteroids\": [");

    /// <summary>A star in the center, whose heat ends at 200 px, and the ship's start left of it.</summary>
    private const string StarJson = """
        "start": { "x": -400, "y": 0, "nearest": 500, "farthest": 900, "apart": 300 },
          "star": {
            "x": 0, "y": 0, "radius": 100,
            "gravity": { "surface": 150, "reach": 1000, "fallDrag": 2, "boostFade": 40 },
            "heat": { "reach": 100, "interval": 0.5, "rim": 3, "surface": 9 }
          },
        """;

    private static readonly string WithStar = ValidJson.Replace("\"asteroids\": [", $"{StarJson}\n  \"asteroids\": [");

    /// <summary>The one arena of a folder with only this file.</summary>
    private static Result<ArenaCatalog> Parse(string json)
    {
        return ArenaCatalog.Parse([new DataFile("test-field.json", json)], TestDebris.Kinds);
    }

    private static ArenaLayout Parsed(string json)
    {
        var result = Parse(json);
        Assert.True(result.IsSuccess, result.Error);
        return result.Value!.First;
    }

    [Fact]
    public void Valid_json_is_parsed()
    {
        var arena = Parsed(ValidJson);

        Assert.Equal("test-field", arena.Id);
        Assert.Equal("Test field", arena.Name);
        Assert.Equal(2000, arena.Radius);
        Assert.Equal(0.4, arena.Bounce);
        Assert.Equal([new Asteroid(500, -300, 80), new Asteroid(-900, 100, 120)], arena.Asteroids);
        Assert.Equal(new DronePlacement(300, 300, 15, 20), arena.Drones[0]);
        Assert.Equal(new DronePatrol(0, -400, 100), arena.Drones[1].Patrol);
        Assert.Null(arena.Drones[1].Gun);
        Assert.Equal(new GunParameters(600, 1, 2, 15, 500), arena.Drones[2].Gun);
        Assert.Equal(new DroneKnockParameters(0.5, 3), arena.DroneKnock);
        Assert.Equal(25, arena.Pickups!.Radius);
        Assert.Equal(new PickupValues(40, 15), arena.Pickups.Energy);
        Assert.Equal(new PickupValues(20, 30), arena.Pickups.Repair);
        Assert.Equal([new PickupSpot(PickupKind.Energy, 700, 600), new PickupSpot(PickupKind.Repair, -700, -600)], arena.Pickups.Spots);
        Assert.Equal(new PortalRules(0, 1500, 60, 30, 2, HitResetsCharge: false), arena.Portal);
    }

    /// <summary>The beam's circles of radius 10 lie at -20 and 20 on its length; doubled and turned by 90 degrees they are 40 px above and below its middle.</summary>
    [Fact]
    public void Debris_is_placed_turned_and_scaled_among_the_obstacles()
    {
        var arena = Parsed(ValidJson);

        Assert.Equal(["lump", "beam"], arena.Pieces.Select(piece => piece.Kind.Id));
        Circle[] expected = [new(new Vec2(500, -300), 80), new(new Vec2(-900, 100), 120), new(new Vec2(600, -900), 16), new(new Vec2(100, 1060), 20), new(new Vec2(100, 1140), 20)];
        Assert.All(arena.Obstacles.Zip(expected), pair => AssertClose(pair.Second, pair.First));
        Assert.Equal(expected.Length, arena.Obstacles.Count());
        Assert.Equal([80, 120, 16, 60], arena.Detours.Select(circle => circle.Radius));
    }

    /// <summary>The lump at (-600, 900) is within the loose radius of 15: it is no obstacle, but it stops shots once the fight puts it in.</summary>
    [Fact]
    public void Small_debris_is_loose_and_no_obstacle()
    {
        var arena = Parsed(ValidJson);

        var piece = Assert.Single(arena.LoosePieces);
        Assert.Equal(new Circle(new Vec2(-600, 900), 10), piece.Shape);
        Assert.Equal(Math.PI / 2, piece.Heading, 6);
        Assert.Equal(Vec2.Zero, piece.Velocity);
        Assert.DoesNotContain(piece.Shape, arena.Obstacles);
        Assert.Contains(piece.Shape, (arena with { Adrift = arena.LoosePieces }).Cover);
    }

    /// <summary>With heavy pieces up to 20 the lump of radius 16 is loose too, and still an obstacle, where it lies now; the beam of 60 stays fixed.</summary>
    [Fact]
    public void Heavy_debris_is_loose_and_an_obstacle()
    {
        var arena = Parsed(ValidJson.Replace("\"blastPush\": 200", "\"blastPush\": 200, \"heavy\": { \"radius\": 20, \"mass\": 4 }"));

        Assert.Equal([false, true], arena.LoosePieces.Select(piece => piece.IsHeavy));
        var heavy = arena.LoosePieces[1];
        Assert.Contains(heavy.Shape, arena.Obstacles);
        Assert.Contains(heavy.Shape, arena.Detours);
        Assert.DoesNotContain(heavy.Shape, arena.Fixed);
        var moved = heavy with { Position = new Vec2(-600, -900) };
        Assert.Equal([moved.Shape], (arena with { Adrift = [moved] }).Obstacles.Except(arena.Fixed));
        Assert.Equal(["beam"], arena.Pieces.Select(piece => piece.Kind.Id));
    }

    [Fact]
    public void A_planet_is_an_obstacle_that_pulls()
    {
        var arena = Parsed(WithPlanet);

        Assert.Equal(new Planet(900, 900, 200, new GravityParameters(150, 1000, 2, 40), new ImpactParameters(120, 0.05)), arena.Planet);
        var shape = new Circle(new Vec2(900, 900), 200);
        Assert.Contains(shape, arena.Fixed);
        Assert.Contains(shape, arena.Obstacles);
        Assert.Contains(shape, arena.Cover);
        Assert.Contains(shape, arena.Detours);
        Assert.Equal(new Pull(new Vec2(0, 150), 2, 40), arena.PullAt(new Vec2(900, 700)));
    }

    [Theory]
    [InlineData("\"planet\": {", "\"unused\": {")]
    [InlineData("\"planet\": {", "\"planet\": null, \"unused\": {")]
    public void An_arena_without_a_planet_does_not_pull(string validText, string otherText)
    {
        var arena = Parsed(WithPlanet.Replace(validText, otherText));

        Assert.Null(arena.Planet);
        Assert.Equal(default, arena.PullAt(new Vec2(900, 700)));
    }

    /// <summary>It stops ships and shots at its surface, but enemies fly round its heat.</summary>
    [Fact]
    public void A_star_is_an_obstacle_that_pulls_and_burns()
    {
        var arena = Parsed(WithStar);

        Assert.Equal(new Star(0, 0, 100, new GravityParameters(150, 1000, 2, 40), new HeatParameters(100, 0.5, 3, 9)), arena.Star);
        Assert.Equal(new ArenaStart(-400, 0, 500, 900, 300), arena.Start);
        Assert.Equal(new Vec2(-400, 0), arena.ShipStart);
        Assert.Contains(new Circle(Vec2.Zero, 100), arena.Fixed);
        Assert.Contains(new Circle(Vec2.Zero, 100), arena.Cover);
        Assert.Contains(new Circle(Vec2.Zero, 200), arena.Detours);
        Assert.Equal(new Pull(new Vec2(150, 0), 2, 40), arena.PullAt(new Vec2(-100, 0)));
        Assert.Equal([0, 3, 6, 9], new double[] { -201, -199.9999, -150, -100 }.Select(x => Math.Round(arena.Star!.DamageAt(new Vec2(x, 0)), 3)));
    }

    /// <summary>A pickup may lie in the heat, for a pilot who dares to fetch it.</summary>
    [Fact]
    public void A_pickup_may_lie_in_the_heat()
    {
        Assert.Equal(new Vec2(150, 0), Parsed(WithStar.Replace("\"x\": 700, \"y\": 600", "\"x\": 150, \"y\": 0")).Pickups!.Spots[0].Center);
    }

    [Theory]
    [InlineData("\"y\": 0, \"radius\": 100", "\"y\": 0, \"radius\": 0", "'star.radius'")]
    [InlineData("\"y\": 0, \"radius\": 100", "\"y\": 0, \"radius\": 400", "'star' must not cover the ship's 'start'")]
    [InlineData("\"y\": 0, \"radius\": 100", "\"y\": 1950, \"radius\": 100", "'star' must lie wholly inside the arena")]
    [InlineData("\"heat\": { \"reach\": 100", "\"heat\": { \"reach\": 350", "'start' must lie outside the heat")]
    [InlineData("\"heat\": { \"reach\": 100", "\"heat\": { \"reach\": 290", "'drones[0]' must lie outside the heat", "\"x\": 300, \"y\": 300", "\"x\": 250, \"y\": 250")]
    [InlineData("\"x\": 0, \"y\": 1500", "\"x\": 0, \"y\": 220", "'portal' must lie outside the heat")]
    [InlineData("\"gravity\": {", "\"gravity\": null, \"unused\": {", "'star.gravity' must be an object")]
    [InlineData("\"heat\": {", "\"heat\": null, \"unused\": {", "'star.heat' must be an object")]
    [InlineData("\"heat\": { \"reach\": 100", "\"heat\": { \"reach\": 0", "'star.heat.reach'")]
    [InlineData("\"interval\": 0.5", "\"interval\": 0", "'star.heat.interval'")]
    [InlineData("\"rim\": 3", "\"rim\": -1", "'star.heat.rim'")]
    [InlineData("\"surface\": 9", "\"surface\": 2", "'star.heat.surface'")]
    [InlineData("\"x\": -400, \"y\": 0", "\"x\": -2400, \"y\": 0", "'start' must lie inside the arena")]
    [InlineData("\"x\": -400, \"y\": 0", "\"x\": -900, \"y\": 100", "'asteroids[1]' must not cover the ship's 'start'")]
    [InlineData("\"x\": -400, \"y\": 0", "\"x\": -300, \"y\": -300", "'drones[1]' must not cover the ship's 'start'")]
    [InlineData("\"nearest\": 500", "\"nearest\": 0", "'start.nearest'")]
    [InlineData("\"farthest\": 900", "\"farthest\": 400", "'start.farthest'")]
    [InlineData("\"apart\": 300", "\"apart\": -1", "'start.apart'")]
    public void A_bad_star_or_start_is_refused_naming_the_value(string validText, string badText, string expected, string? alsoValid = null, string? alsoBad = null)
    {
        Assert.Contains(validText, WithStar);
        var json = WithStar.Replace(validText, badText);
        var result = Parse(alsoValid is null ? json : json.Replace(alsoValid, alsoBad));

        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Error);
    }

    [Fact]
    public void An_arena_with_a_planet_and_a_star_is_refused()
    {
        var result = Parse(WithStar.Replace("\"asteroids\": [", $"{PlanetJson}\n  \"asteroids\": ["));

        Assert.False(result.IsSuccess);
        Assert.Contains("a 'planet' or a 'star', not both", result.Error);
    }

    [Theory]
    [InlineData("\"y\": 900, \"radius\": 200", "\"y\": 900, \"radius\": 0", "'planet.radius'")]
    [InlineData("\"x\": 900, \"y\": 900", "\"x\": 150, \"y\": 0", "'planet' must not cover the arena center")]
    [InlineData("\"x\": 900, \"y\": 900", "\"x\": 1900, \"y\": 0", "'planet' must lie wholly inside the arena")]
    [InlineData("\"x\": 900, \"y\": 900", "\"x\": 500, \"y\": 500", "must keep clear of the obstacle at (500, 500)")]
    [InlineData("\"gravity\": {", "\"gravity\": null, \"unused\": {", "'planet.gravity' must be an object")]
    [InlineData("\"surface\": 150", "\"surface\": 0", "'planet.gravity.surface'")]
    [InlineData("\"reach\": 1000", "\"reach\": -1", "'planet.gravity.reach'")]
    [InlineData("\"fallDrag\": 2", "\"fallDrag\": -1", "'planet.gravity.fallDrag'")]
    [InlineData("\"boostFade\": 40", "\"boostFade\": 0", "'planet.gravity.boostFade'")]
    [InlineData("\"impact\": {", "\"impact\": null, \"unused\": {", "'planet.impact' must be an object")]
    [InlineData("\"freeSpeed\": 120", "\"freeSpeed\": -1", "'planet.impact.freeSpeed'")]
    [InlineData("\"damagePerSpeed\": 0.05", "\"damagePerSpeed\": 0", "'planet.impact.damagePerSpeed'")]
    public void A_bad_planet_is_refused_naming_the_value(string validText, string badText, string expected)
    {
        var json = WithPlanet.Replace(validText, badText);
        Assert.NotEqual(WithPlanet, json);

        var result = Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena file test-field.json", result.Error);
        Assert.Contains(expected, result.Error);
    }

    [Theory]
    [InlineData("\"loose\": {", "\"unused\": {")]
    [InlineData("\"loose\": {", "\"loose\": null, \"unused\": {")]
    public void An_arena_without_loose_rules_has_only_fixed_debris(string validText, string otherText)
    {
        var arena = Parsed(ValidJson.Replace(validText, otherText));

        Assert.Empty(arena.LoosePieces);
        Assert.Equal(3, arena.Pieces.Count);
    }

    private static void AssertClose(Circle expected, Circle actual)
    {
        Assert.Equal(expected.Center.X, actual.Center.X, 6);
        Assert.Equal(expected.Center.Y, actual.Center.Y, 6);
        Assert.Equal(expected.Radius, actual.Radius, 6);
    }

    [Theory]
    [InlineData("\"debris\": [", "\"unused\": [")]
    [InlineData("\"debris\": [", "\"debris\": null, \"unused\": [")]
    public void An_arena_without_debris_is_allowed(string validText, string otherText)
    {
        var arena = Parsed(ValidJson.Replace(validText, otherText));

        Assert.Empty(arena.Pieces);
        Assert.Equal(2, arena.Obstacles.Count());
    }

    [Theory]
    [InlineData("\"portal\": {", "\"unused\": {")]
    [InlineData("\"portal\": {", "\"portal\": null, \"unused\": {")]
    public void An_arena_without_a_portal_is_allowed(string validText, string otherText)
    {
        var arena = Parsed(ValidJson.Replace(validText, otherText));

        Assert.Null(arena.Portal);
    }

    [Theory]
    [InlineData("\"charge\": 2", "\"charge\": 2, \"hitResetsCharge\": true", true)]
    [InlineData("\"opensAfter\": 30", "\"opensAfter\": 0", false)]
    public void The_portal_may_open_at_once_and_a_hit_may_reset_its_charge(string validText, string otherText, bool hitResets)
    {
        var arena = Parsed(ValidJson.Replace(validText, otherText));

        Assert.Equal(hitResets, arena.Portal!.HitResetsCharge);
    }

    [Theory]
    [InlineData("\"pickups\": {", "\"unused\": {")]
    [InlineData("\"pickups\": {", "\"pickups\": null, \"unused\": {")]
    public void An_arena_without_pickups_is_allowed(string validText, string otherText)
    {
        var arena = Parsed(ValidJson.Replace(validText, otherText));

        Assert.Null(arena.Pickups);
    }

    [Theory]
    [InlineData("\"bounce\": 0.4", "\"bounce\": 0")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": 1")]
    [InlineData("""
        { "x": 500, "y": -300, "radius": 80 },
            { "x": -900, "y": 100, "radius": 120 }
        """, "")]
    public void Edge_values_are_allowed(string validText, string edgeText)
    {
        var json = ValidJson.Replace(validText, edgeText);
        Assert.NotEqual(ValidJson, json);

        var result = Parse(json);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
    [InlineData("\"id\": \"test-field\",", "")]
    [InlineData("\"id\": \"test-field\"", "\"id\": \" \"")]
    [InlineData("\"id\": \"test-field\"", "\"id\": \"other-field\"")]
    [InlineData("\"name\": \"Test field\",", "")]
    [InlineData("\"name\": \"Test field\"", "\"name\": null")]
    [InlineData("\"radius\": 2000", "\"radius\": 0")]
    [InlineData("\"radius\": 2000,", "")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": -0.1")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": 1.5")]
    [InlineData("\"bounce\": 0.4", "\"bounce\": \"soft\"")]
    [InlineData("\"asteroids\": [", "\"asteroids\": null, \"unused\": [")]
    [InlineData("\"asteroids\": [", "\"unused\": [")]
    [InlineData("{ \"x\": 500, \"y\": -300, \"radius\": 80 }", "null")]
    [InlineData("\"radius\": 80", "\"radius\": 0")]
    [InlineData("\"radius\": 80", "\"radius\": -5")]
    [InlineData("\"x\": 500, ", "")]
    [InlineData("\"x\": 500", "\"x\": 1950")]
    [InlineData("\"x\": 500, \"y\": -300", "\"x\": 50, \"y\": 0")]
    [InlineData("{ \"kind\": \"lump\", \"x\": 600, \"y\": -900, \"scale\": 1.6 }", "null")]
    [InlineData("\"kind\": \"lump\"", "\"kind\": \"couch\"")]
    [InlineData("\"kind\": \"lump\"", "\"kind\": null")]
    [InlineData("\"kind\": \"lump\", ", "")]
    [InlineData("\"scale\": 2", "\"scale\": 0")]
    [InlineData("\"x\": 100, \"y\": 1100", "\"x\": 0, \"y\": 1950")]
    [InlineData("\"x\": 100, \"y\": 1100", "\"x\": 0, \"y\": 45")]
    [InlineData("\"x\": 100, \"y\": 1100", "\"x\": 300, \"y\": 280")]
    [InlineData("\"x\": 100, \"y\": 1100", "\"x\": 700, \"y\": 580")]
    [InlineData("\"x\": 100, \"y\": 1100", "\"x\": 0, \"y\": 1480")]
    [InlineData("\"radius\": 15, \"mass\"", "\"radius\": 0, \"mass\"")]
    [InlineData("\"mass\": 0.2", "\"mass\": 0")]
    [InlineData("\"drag\": 1,", "\"drag\": 0,")]
    [InlineData("\"maxSpeed\": 600", "\"maxSpeed\": 0")]
    [InlineData("\"spin\": 4", "\"spin\": -1")]
    [InlineData("\"hitPush\": 8, ", "")]
    [InlineData("\"hitPush\": 8", "\"hitPush\": -8")]
    [InlineData("\"blastPush\": 200", "\"blastPush\": -1")]
    [InlineData("\"branchPush\": 0.5", "\"branchPush\": 1.5")]
    [InlineData("\"blastPush\": 200", "\"blastPush\": 200, \"heavy\": { \"radius\": 15, \"mass\": 4 }")]
    [InlineData("\"blastPush\": 200", "\"blastPush\": 200, \"heavy\": { \"radius\": 20, \"mass\": 0 }")]
    [InlineData("\"blastPush\": 200", "\"blastPush\": 200, \"heavy\": { \"radius\": 20 }")]
    [InlineData("\"droneKnock\": {", "\"unused\": {")]
    [InlineData("\"droneKnock\": {", "\"droneKnock\": null, \"unused\": {")]
    [InlineData("\"mass\": 0.5", "\"mass\": 0")]
    [InlineData("\"recovery\": 3", "\"recovery\": -1")]
    [InlineData("\"drones\": [", "\"unused\": [")]
    [InlineData("\"drones\": [", "\"drones\": null, \"unused\": [")]
    [InlineData("{ \"x\": 300, \"y\": 300, \"radius\": 15, \"hull\": 20 }", "null")]
    [InlineData("\"radius\": 15, \"hull\": 20 }", "\"radius\": 0, \"hull\": 20 }")]
    [InlineData("\"radius\": 15, \"hull\": 20 }", "\"radius\": 15, \"hull\": 0 }")]
    [InlineData("\"radius\": 15, \"hull\": 20 }", "\"radius\": 15 }")]
    [InlineData("\"x\": 300, \"y\": 300", "\"x\": 10, \"y\": 0")]
    [InlineData("\"x\": 300, \"y\": 300", "\"x\": 1990, \"y\": 0")]
    [InlineData("\"x\": 300, \"y\": 300", "\"x\": 450, \"y\": -280")]
    [InlineData("\"speed\": 100", "\"speed\": 0")]
    [InlineData("\"x\": 0, \"y\": -400", "\"x\": 0, \"y\": 0")]
    [InlineData("\"x\": 0, \"y\": -400", "\"x\": 0, \"y\": -1800")]
    [InlineData("\"x\": 0, \"y\": -400", "\"x\": 600, \"y\": 600")]
    [InlineData("\"x\": 0, \"y\": -400", "\"x\": -600, \"y\": 350")]
    [InlineData("\"range\": 600", "\"range\": 0")]
    [InlineData("\"windUp\": 1", "\"windUp\": 0")]
    [InlineData("\"cooldown\": 2", "\"cooldown\": -1")]
    [InlineData("\"damage\": 15", "\"damage\": 0")]
    [InlineData("\"roundSpeed\": 500", "\"roundSpeed\": -500")]
    [InlineData(", \"roundSpeed\": 500", "")]
    [InlineData("\"radius\": 25", "\"radius\": 0")]
    [InlineData("\"energy\": {", "\"unused\": {")]
    [InlineData("\"repair\": {", "\"repair\": null, \"unused\": {")]
    [InlineData("\"amount\": 40", "\"amount\": 0")]
    [InlineData("\"respawn\": 30", "\"respawn\": -1")]
    [InlineData("\"spots\": [", "\"spots\": null, \"unused\": [")]
    [InlineData("{ \"kind\": \"energy\", \"x\": 700, \"y\": 600 }", "null")]
    [InlineData("\"kind\": \"energy\"", "\"kind\": \"ammo\"")]
    [InlineData("\"kind\": \"energy\"", "\"kind\": 7")]
    [InlineData("\"kind\": \"energy\", ", "")]
    [InlineData("\"x\": 700, \"y\": 600", "\"x\": 1990, \"y\": 0")]
    [InlineData("\"x\": 700, \"y\": 600", "\"x\": 10, \"y\": 0")]
    [InlineData("\"x\": 700, \"y\": 600", "\"x\": 520, \"y\": -300")]
    [InlineData("\"x\": 700, \"y\": 600", "\"x\": 330, \"y\": 300")]
    [InlineData("\"x\": 700, \"y\": 600", "\"x\": -300, \"y\": -560")]
    [InlineData("\"radius\": 60", "\"radius\": 0")]
    [InlineData("\"opensAfter\": 30", "\"opensAfter\": -1")]
    [InlineData("\"charge\": 2", "\"charge\": 0")]
    [InlineData(", \"charge\": 2", "")]
    [InlineData("\"x\": 0, \"y\": 1500", "\"x\": 0, \"y\": 1950")]
    [InlineData("\"x\": 0, \"y\": 1500", "\"x\": 0, \"y\": 30")]
    [InlineData("\"x\": 0, \"y\": 1500", "\"x\": 500, \"y\": -200")]
    [InlineData("\"x\": 0, \"y\": 1500", "\"x\": -300, \"y\": -450")]
    [InlineData("\"x\": 0, \"y\": 1500", "\"x\": 700, \"y\": 680")]
    public void Bad_or_missing_values_return_an_error_naming_the_file(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena file test-field.json", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Unusable_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena file test-field.json", result.Error);
    }
}

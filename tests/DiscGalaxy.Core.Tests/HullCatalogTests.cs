using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class HullCatalogTests
{
    private const string ValidHull = """
            {
              "id": "dart",
              "name": "Dart",
              "acceleration": 300,
              "brakeDeceleration": 450,
              "strafeAcceleration": 200,
              "maxSpeed": 500,
              "turnRate": 3.5,
              "assistDrag": 0.2,
              "assistMode": "sideGrip",
              "assistGrip": 3,
              "assistSteerRate": 2.5,
              "hull": [ { "x": 20, "y": 0 }, { "x": -14, "y": -12 }, { "x": -8, "y": 0 }, { "x": -14, "y": 12 } ],
              "slots": [ { "mount": "turret", "pod": { "x": -6, "y": -5 }, "weapon": "autocannon" }, { "mount": "fixed", "pod": { "x": -6, "y": 5 }, "weapon": "beam" } ],
              "hullPoints": 80,
              "shield": { "energyPerSecond": 12, "energyPerDamage": 1.5, "radius": 28, "maxSeconds": 1.2, "cooldown": 2 },
              "energy": {
                "capacity": 120,
                "rechargePerSecond": 15,
                "combinedFireFactor": 1.5
              },
              "afterburner": {
                "acceleration": 900,
                "maxSpeed": 800,
                "energyPerSecond": 25,
                "slowdown": 250
              },
              "dash": {
                "energyPerDash": 20,
                "speed": 700,
                "seconds": 0.2,
                "cooldown": 0.8,
                "doubleTapSeconds": 0.25
              },
              "mounts": {
                "engine": { "x": -6, "y": 0 },
                "thrusters": [ { "x": 8, "y": -2 }, { "x": 8, "y": 2 } ]
              }
            }
        """;

    private const string FirstSlot = "{ \"mount\": \"turret\", \"pod\": { \"x\": -6, \"y\": -5 }, \"weapon\": \"autocannon\" }";

    private const string SecondSlot = "{ \"mount\": \"fixed\", \"pod\": { \"x\": -6, \"y\": 5 }, \"weapon\": \"beam\" }";

    private static readonly string ValidJson = Catalog(ValidHull);

    /// <summary>The valid hull under another id, with Overcharge (decision 0033).</summary>
    private static readonly string SignedHull = ValidHull.Replace("\"dart\"", "\"signed\"").Replace("\"hullPoints\": 80,", """
              "hullPoints": 80,
              "signature": {
                "kind": "overcharge",
                "name": "Overcharge",
                "energy": 25,
                "seconds": 4,
                "cooldown": 18,
                "overcharge": { "rechargeFactor": 3, "stallSeconds": 3 }
              },
        """);

    /// <summary>The valid hull under another id, with Ram (decision 0034).</summary>
    private static readonly string RamHull = ValidHull.Replace("\"dart\"", "\"rammer\"").Replace("\"hullPoints\": 80,", """
              "hullPoints": 80,
              "signature": {
                "kind": "ram",
                "name": "Ram",
                "energy": 35,
                "seconds": 0.5,
                "cooldown": 7,
                "ram": { "speed": 950, "damage": 60, "halfAngle": 0.7 }
              },
        """);

    /// <summary>The valid hull under another id, with Reflect (decision 0035).</summary>
    private static readonly string ReflectHull = ValidHull.Replace("\"dart\"", "\"reflector\"").Replace("\"hullPoints\": 80,", """
              "hullPoints": 80,
              "signature": {
                "kind": "reflect",
                "name": "Reflect",
                "energy": 20,
                "seconds": 0.5,
                "cooldown": 3,
                "reflect": { "damageFactor": 2, "speedFactor": 1.5, "roundSeconds": 1.2 }
              },
        """);

    private static readonly IReadOnlyList<HullSlot> Slots =
    [
        new(MountKind.Turret, new(-6, -5), "autocannon"),
        new(MountKind.Fixed, new(-6, 5), "beam"),
    ];

    private static readonly ShipMounts Mounts = new(new(-6, 0), [new(8, -2), new(8, 2)]);

    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = HullCatalog.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        var hull = Assert.Single(result.Value!.Hulls);
        var expected = new ShipParameters(
            "dart", "Dart", 300, 450, 200, 500, 3.5, 0.2, FlightAssistMode.SideGrip, 3, 2.5, new EnergyParameters(120, 15, 1.5), new AfterburnerParameters(900, 800, 25, 250), TestHulls.Dart, Slots, 80, new ShieldParameters(12, 1.5, 28, 1.2, 2), new DashParameters(20, 700, 0.2, 0.8, 0.25), Mounts);
        Assert.Equal(TestHulls.Dart, hull.Hull);
        Assert.Equal(Slots, hull.Slots);
        Assert.Equal(["autocannon", "beam"], hull.StartingWeapons);
        Assert.Equal(Mounts.Engine, hull.Mounts.Engine);
        Assert.Equal(Mounts.Thrusters, hull.Mounts.Thrusters);
        // Lists compare by reference inside a record, so the rest is compared with the expected lists put in.
        Assert.Equal(expected, hull with { Hull = TestHulls.Dart, Slots = Slots, Mounts = Mounts });
        Assert.Same(hull, result.Value.First);
        Assert.True(hull.HeavyWeapons);
    }

    [Fact]
    public void The_game_hull_data_is_valid_and_each_hull_is_armed_with_its_starting_weapons()
    {
        var weapons = GameDataFiles.Weapons();

        foreach (var hull in GameDataFiles.Hulls().Hulls)
        {
            var armed = weapons.Arm(hull, hull.StartingWeapons);
            Assert.True(armed.IsSuccess, armed.Error);
        }
    }

    [Fact]
    public void Every_built_in_game_weapon_starts_in_a_slot_of_a_game_hull()
    {
        var starting = GameDataFiles.Hulls().Hulls.SelectMany(hull => hull.StartingWeapons).ToList();

        var builtIn = GameDataFiles.Weapons().Weapons.Where(weapon => weapon.BuiltIn).Select(weapon => weapon.Id);

        Assert.All(builtIn, id => Assert.Contains(id, starting));
    }

    [Theory]
    [InlineData("dart", true)]
    [InlineData("brick", true)]
    [InlineData("wedge", false)]
    public void A_hull_is_found_by_its_id(string id, bool found)
    {
        var catalog = HullCatalog.Parse(Catalog(ValidHull, ValidHull.Replace("\"dart\"", "\"brick\""))).Value!;

        var hull = catalog.Find(id);

        Assert.Equal(found ? id : null, hull?.Id);
        Assert.Equal("dart", catalog.First.Id);
    }

    [Theory]
    [InlineData("\"assistDrag\": 0.2", "\"assistDrag\": 0")]
    [InlineData("\"assistGrip\": 3", "\"assistGrip\": 0")]
    [InlineData("\"assistSteerRate\": 2.5", "\"assistSteerRate\": 0")]
    [InlineData("\"rechargePerSecond\": 15,", "\"rechargePerSecond\": 0,")]
    [InlineData("\"combinedFireFactor\": 1.5", "\"combinedFireFactor\": 1")]
    [InlineData("\"energyPerDamage\": 1.5", "\"energyPerDamage\": 0")]
    public void Zero_assist_and_recharge_values_are_allowed(string validText, string zeroText)
    {
        var result = HullCatalog.Parse(ValidJson.Replace(validText, zeroText));

        Assert.True(result.IsSuccess, result.Error);
    }

    [Fact]
    public void A_hull_can_refuse_heavy_weapons()
    {
        var result = HullCatalog.Parse(ValidJson.Replace("\"hullPoints\": 80,", "\"hullPoints\": 80, \"heavyWeapons\": false,"));

        Assert.True(result.IsSuccess, result.Error);
        Assert.False(result.Value!.First.HeavyWeapons);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Two_to_four_slots_are_allowed_with_the_same_weapon(int count)
    {
        var slots = string.Join(", ", Enumerable.Repeat(FirstSlot, count));
        var json = ValidJson.Replace($"{FirstSlot}, {SecondSlot}", slots);
        Assert.NotEqual(ValidJson, json);

        var result = HullCatalog.Parse(json);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(Enumerable.Repeat("autocannon", count), result.Value!.First.StartingWeapons);
    }

    [Theory]
    [InlineData("drag", FlightAssistMode.Drag)]
    [InlineData("sideGrip", FlightAssistMode.SideGrip)]
    [InlineData("steering", FlightAssistMode.Steering)]
    public void Assist_mode_names_are_parsed(string name, FlightAssistMode expected)
    {
        var result = HullCatalog.Parse(ValidJson.Replace("\"sideGrip\"", $"\"{name}\""));

        Assert.Equal(expected, result.Value?.First.AssistMode);
    }

    [Theory]
    [InlineData("\"id\": \"dart\",", "")]
    [InlineData("\"id\": \"dart\"", "\"id\": \" \"")]
    [InlineData("\"name\": \"Dart\"", "\"name\": null")]
    [InlineData("\"acceleration\": 300", "\"acceleration\": 0")]
    [InlineData("\"acceleration\": 300", "\"acceleration\": \"fast\"")]
    [InlineData("\"brakeDeceleration\": 450", "\"brakeDeceleration\": -1")]
    [InlineData("\"strafeAcceleration\": 200", "\"strafeAcceleration\": 0")]
    [InlineData("\"maxSpeed\": 500", "\"maxSpeed\": -1")]
    [InlineData("\"turnRate\": 3.5", "\"turnRate\": 0")]
    [InlineData("\"assistDrag\": 0.2", "\"assistDrag\": -0.1")]
    [InlineData("\"assistGrip\": 3", "\"assistGrip\": -1")]
    [InlineData("\"assistSteerRate\": 2.5", "\"assistSteerRate\": -1")]
    [InlineData("\"hull\": [", "\"unused\": [")]
    [InlineData("\"hull\": [", "\"hull\": null, \"unused\": [")]
    [InlineData(", { \"x\": -8, \"y\": 0 }, { \"x\": -14, \"y\": 12 }", "")]
    [InlineData("{ \"x\": -8, \"y\": 0 }", "null")]
    [InlineData("{ \"x\": -8, \"y\": 0 }", "{ \"x\": -8 }")]
    [InlineData("{ \"x\": -8, \"y\": 0 }", "{ \"x\": \"far\", \"y\": 0 }")]
    [InlineData("{ \"x\": -14, \"y\": -12 }, { \"x\": -8, \"y\": 0 }, { \"x\": -14, \"y\": 12 }", "{ \"x\": 0, \"y\": 0 }, { \"x\": -20, \"y\": 0 }")]
    [InlineData("\"assistMode\": \"sideGrip\"", "\"assistMode\": \"sideways\"")]
    [InlineData("\"assistMode\": \"sideGrip\"", "\"assistMode\": 7")]
    [InlineData("\"assistDrag\": 0.2,", "")]
    [InlineData("\"assistMode\": \"sideGrip\",", "")]
    [InlineData("\"capacity\": 120", "\"capacity\": 0")]
    [InlineData("\"rechargePerSecond\": 15,", "\"rechargePerSecond\": -1,")]
    [InlineData("\"combinedFireFactor\": 1.5", "\"combinedFireFactor\": 0.9")]
    [InlineData("\"combinedFireFactor\": 1.5", "\"unused\": 1.5")]
    [InlineData("\"acceleration\": 900", "\"acceleration\": 0")]
    [InlineData("\"maxSpeed\": 800", "\"maxSpeed\": 500")]
    [InlineData("\"maxSpeed\": 800", "\"maxSpeed\": 400")]
    [InlineData("\"energyPerSecond\": 25", "\"energyPerSecond\": 0")]
    [InlineData("\"slowdown\": 250", "\"slowdown\": -1")]
    [InlineData("\"capacity\": 120,", "")]
    [InlineData("\"energy\": {", "\"energy\": null, \"unused\": {")]
    [InlineData("\"afterburner\": {", "\"afterburner\": null, \"unused\": {")]
    [InlineData("\"afterburner\": {", "\"unused\": {")]
    [InlineData("\"slots\": [", "\"unused\": [")]
    [InlineData("\"slots\": [", "\"slots\": null, \"unused\": [")]
    [InlineData($", {SecondSlot}", "")]
    [InlineData(SecondSlot, $"{SecondSlot}, {SecondSlot}, {SecondSlot}, {SecondSlot}")]
    [InlineData(SecondSlot, "null")]
    [InlineData("\"mount\": \"fixed\"", "\"mount\": \"wing\"")]
    [InlineData("\"mount\": \"fixed\"", "\"mount\": 7")]
    [InlineData("\"mount\": \"fixed\", ", "")]
    [InlineData("\"pod\": { \"x\": -6, \"y\": 5 }", "\"pod\": null")]
    [InlineData("\"pod\": { \"x\": -6, \"y\": 5 }", "\"pod\": { \"x\": -6, \"y\": 20 }")]
    [InlineData("\"pod\": { \"x\": -6, \"y\": 5 }", "\"pod\": { \"x\": -6 }")]
    [InlineData(", \"weapon\": \"beam\"", "")]
    [InlineData("\"weapon\": \"beam\"", "\"weapon\": null")]
    [InlineData("\"weapon\": \"beam\"", "\"weapon\": \" \"")]
    [InlineData("\"hullPoints\": 80", "\"hullPoints\": 0")]
    [InlineData("\"hullPoints\": 80", "\"hullPoints\": 80, \"mass\": 0")]
    [InlineData("\"hullPoints\": 80,", "")]
    [InlineData("\"hullPoints\": 80,", "\"hullPoints\": 80, \"heavyWeapons\": 0,")]
    [InlineData("\"shield\": {", "\"shield\": null, \"unused\": {")]
    [InlineData("\"shield\": {", "\"unused\": {")]
    [InlineData("\"energyPerSecond\": 12", "\"energyPerSecond\": 0")]
    [InlineData("\"energyPerDamage\": 1.5", "\"energyPerDamage\": -1")]
    [InlineData("\"radius\": 28", "\"radius\": 20")]
    [InlineData(", \"radius\": 28", "")]
    [InlineData("\"maxSeconds\": 1.2", "\"maxSeconds\": 0")]
    [InlineData("\"maxSeconds\": 1.2, ", "")]
    [InlineData("\"cooldown\": 2 ", "\"cooldown\": 0 ")]
    [InlineData(", \"cooldown\": 2 ", " ")]
    [InlineData("\"dash\": {", "\"unused\": {")]
    [InlineData("\"dash\": {", "\"dash\": null, \"unused\": {")]
    [InlineData("\"energyPerDash\": 20", "\"energyPerDash\": 0")]
    [InlineData("\"energyPerDash\": 20", "\"energyPerDash\": 121")]
    [InlineData("\"speed\": 700", "\"speed\": 0")]
    [InlineData("\"seconds\": 0.2", "\"seconds\": -0.2")]
    [InlineData("\"cooldown\": 0.8", "\"cooldown\": 0")]
    [InlineData("\"doubleTapSeconds\": 0.25", "\"doubleTapSeconds\": 0")]
    [InlineData("\"cooldown\": 0.8,", "")]
    [InlineData("\"mounts\": {", "\"unused\": {")]
    [InlineData("\"mounts\": {", "\"mounts\": null, \"unused\": {")]
    [InlineData("\"engine\": { \"x\": -6, \"y\": 0 }", "\"engine\": null")]
    [InlineData("\"engine\": { \"x\": -6, \"y\": 0 }", "\"engine\": { \"x\": -12, \"y\": 0 }")]
    [InlineData("\"engine\": { \"x\": -6, \"y\": 0 }", "\"engine\": { \"x\": -6 }")]
    [InlineData("\"thrusters\": [", "\"thrusters\": null, \"unused\": [")]
    [InlineData("{ \"x\": 8, \"y\": 2 }", "{ \"x\": 8, \"y\": -1 }")]
    [InlineData("{ \"x\": 8, \"y\": 2 }", "{ \"x\": 30, \"y\": 2 }")]
    public void Bad_or_missing_values_return_an_error_naming_the_hull_data(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = HullCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Hull data", result.Error);
    }

    [Theory]
    [InlineData("\"maxSpeed\": 500", "\"maxSpeed\": -1", "hulls[1]: 'maxSpeed'")]
    [InlineData("\"pod\": { \"x\": -6, \"y\": 5 }", "\"pod\": { \"x\": -6, \"y\": 20 }", "hulls[1]: 'slots[1].pod'")]
    [InlineData("\"mount\": \"fixed\"", "\"mount\": 7", "hulls[1]: 'slots[1].mount'")]
    public void A_bad_value_is_named_with_its_hull_and_slot(string validText, string badText, string expected)
    {
        var second = ValidHull.Replace("\"dart\"", "\"brick\"").Replace(validText, badText);

        var result = HullCatalog.Parse(Catalog(ValidHull, second));

        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Error);
    }

    [Fact]
    public void A_signature_system_is_parsed_and_a_hull_without_one_has_none()
    {
        var result = HullCatalog.Parse(Catalog(ValidHull, SignedHull));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Null(result.Value!.Hulls[0].Signature);
        var expected = new SignatureParameters(SignatureKind.Overcharge, "Overcharge", 25, 4, 18, new OverchargeParameters(3, 3));
        Assert.Equal(expected, result.Value.Hulls[1].Signature);
        Assert.Equal(3, expected.AfterSeconds);
    }

    [Theory]
    [InlineData("\"kind\": \"overcharge\"", "\"kind\": \"ram-o-matic\"")]
    [InlineData("\"kind\": \"overcharge\"", "\"kind\": 7")]
    [InlineData("\"kind\": \"overcharge\",", "")]
    [InlineData("\"name\": \"Overcharge\"", "\"name\": \" \"")]
    [InlineData("\"energy\": 25", "\"energy\": 0")]
    [InlineData("\"energy\": 25", "\"energy\": 121")]
    [InlineData("\"seconds\": 4,", "\"seconds\": 0,")]
    [InlineData("\"cooldown\": 18", "\"cooldown\": 6.9")]
    [InlineData("\"cooldown\": 18", "\"cooldown\": \"soon\"")]
    [InlineData("\"overcharge\": {", "\"unused\": {")]
    [InlineData("\"overcharge\": {", "\"overcharge\": null, \"unused\": {")]
    [InlineData("\"rechargeFactor\": 3", "\"rechargeFactor\": 0.5")]
    [InlineData("\"stallSeconds\": 3", "\"stallSeconds\": -1")]
    [InlineData("\"signature\": {", "\"signature\": 7, \"unused\": {")]
    public void Bad_or_missing_signature_values_return_an_error_naming_the_hull_data(string validText, string badText)
    {
        var json = Catalog(SignedHull);
        var bad = json.Replace(validText, badText);
        Assert.NotEqual(json, bad);

        var result = HullCatalog.Parse(bad);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Hull data", result.Error);
    }

    [Fact]
    public void Ram_is_parsed_with_its_values_and_no_aftermath()
    {
        var result = HullCatalog.Parse(Catalog(RamHull));

        Assert.True(result.IsSuccess, result.Error);
        var expected = new SignatureParameters(SignatureKind.Ram, "Ram", 35, 0.5, 7, Ram: new RamParameters(950, 60, 0.7));
        Assert.Equal(expected, result.Value!.Hulls[0].Signature);
        Assert.Equal(0, expected.AfterSeconds);
    }

    [Theory]
    [InlineData("\"ram\": {", "\"unused\": {")]
    [InlineData("\"speed\": 950", "\"speed\": 0")]
    [InlineData("\"damage\": 60", "\"damage\": -5")]
    [InlineData("\"halfAngle\": 0.7", "\"halfAngle\": 0")]
    [InlineData("\"halfAngle\": 0.7", "\"halfAngle\": 1.6")]
    [InlineData("\"cooldown\": 7", "\"cooldown\": 0.4")]
    public void Bad_or_missing_ram_values_return_an_error_naming_the_hull_data(string validText, string badText)
    {
        var json = Catalog(RamHull);
        var bad = json.Replace(validText, badText);
        Assert.NotEqual(json, bad);

        var result = HullCatalog.Parse(bad);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Hull data", result.Error);
    }

    [Fact]
    public void Reflect_is_parsed_with_its_values_and_no_aftermath()
    {
        var result = HullCatalog.Parse(Catalog(ReflectHull));

        Assert.True(result.IsSuccess, result.Error);
        var expected = new SignatureParameters(SignatureKind.Reflect, "Reflect", 20, 0.5, 3, Reflect: new ReflectParameters(2, 1.5, 1.2));
        Assert.Equal(expected, result.Value!.Hulls[0].Signature);
        Assert.Equal(0, expected.AfterSeconds);
    }

    [Theory]
    [InlineData("\"reflect\": {", "\"unused\": {")]
    [InlineData("\"damageFactor\": 2", "\"damageFactor\": 0")]
    [InlineData("\"speedFactor\": 1.5", "\"speedFactor\": -1")]
    [InlineData("\"roundSeconds\": 1.2", "\"roundSeconds\": 1.2, \"missileTurnFactor\": 0")]
    [InlineData("\"roundSeconds\": 1.2", "\"roundSeconds\": 0")]
    [InlineData("\"cooldown\": 3", "\"cooldown\": 0.4")]
    public void Bad_or_missing_reflect_values_return_an_error_naming_the_hull_data(string validText, string badText)
    {
        var json = Catalog(ReflectHull);
        var bad = json.Replace(validText, badText);
        Assert.NotEqual(json, bad);

        var result = HullCatalog.Parse(bad);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Hull data", result.Error);
    }

    [Fact]
    public void Two_hulls_with_the_same_id_return_an_error_naming_the_id()
    {
        var result = HullCatalog.Parse(Catalog(ValidHull, ValidHull));

        Assert.False(result.IsSuccess);
        Assert.Contains("'dart'", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{ \"hulls\": null }")]
    [InlineData("{ \"hulls\": [] }")]
    [InlineData("{ \"hulls\": [ null ] }")]
    public void Unusable_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = HullCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Hull data", result.Error);
    }

    private static string Catalog(params string[] hulls)
    {
        return $"{{ \"hulls\": [\n{string.Join(",\n", hulls)}\n] }}";
    }
}

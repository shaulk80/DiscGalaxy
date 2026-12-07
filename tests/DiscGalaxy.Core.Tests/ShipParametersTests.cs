using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ShipParametersTests
{
    private const string ValidJson = """
        {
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
          "slots": [ "autocannon", "beam" ],
          "hullPoints": 80,
          "shield": { "energyPerSecond": 12, "energyPerDamage": 1.5, "radius": 28 },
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
            "pods": [ { "x": -6, "y": -5 }, { "x": -6, "y": 5 } ],
            "engine": { "x": -6, "y": 0 },
            "thrusters": [ { "x": 8, "y": -2 }, { "x": 8, "y": 2 } ]
          }
        }
        """;

    private static readonly IReadOnlyList<string> Slots = ["autocannon", "beam"];

    private static readonly ShipMounts Mounts = new([new(-6, -5), new(-6, 5)], new(-6, 0), [new(8, -2), new(8, 2)]);

    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = ShipParameters.Parse(ValidJson);

        Assert.True(result.IsSuccess);
        var expected = new ShipParameters(
            300, 450, 200, 500, 3.5, 0.2, FlightAssistMode.SideGrip, 3, 2.5, new EnergyParameters(120, 15, 1.5), new AfterburnerParameters(900, 800, 25, 250), TestHulls.Dart, Slots, 80, new ShieldParameters(12, 1.5, 28), new DashParameters(20, 700, 0.2, 0.8, 0.25), Mounts);
        Assert.Equal(TestHulls.Dart, result.Value!.Hull);
        Assert.Equal(Slots, result.Value.Slots);
        Assert.Equal(Mounts.Pods, result.Value.Mounts.Pods);
        Assert.Equal(Mounts.Engine, result.Value.Mounts.Engine);
        Assert.Equal(Mounts.Thrusters, result.Value.Mounts.Thrusters);
        // Lists compare by reference inside a record, so the rest is compared with the expected lists put in.
        Assert.Equal(expected, result.Value with { Hull = TestHulls.Dart, Slots = Slots, Mounts = Mounts });
    }

    [Fact]
    public void The_game_ship_data_is_valid()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "ship.json");

        var result = ShipParameters.Parse(File.ReadAllText(path));

        Assert.True(result.IsSuccess, result.Error);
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
        var result = ShipParameters.Parse(ValidJson.Replace(validText, zeroText));

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("\"autocannon\", \"autocannon\"", 2)]
    [InlineData("\"autocannon\", \"beam\", \"beam\", \"missile\"", 4)]
    public void Two_to_four_slots_are_allowed_with_repeats(string slots, int count)
    {
        var pods = string.Join(", ", Enumerable.Repeat("{ \"x\": -6, \"y\": 0 }", count));
        var json = ValidJson
            .Replace("\"autocannon\", \"beam\"", slots)
            .Replace("{ \"x\": -6, \"y\": -5 }, { \"x\": -6, \"y\": 5 }", pods);

        var result = ShipParameters.Parse(json);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(count, result.Value!.Slots.Count);
    }

    [Theory]
    [InlineData("drag", FlightAssistMode.Drag)]
    [InlineData("sideGrip", FlightAssistMode.SideGrip)]
    [InlineData("steering", FlightAssistMode.Steering)]
    public void Assist_mode_names_are_parsed(string name, FlightAssistMode expected)
    {
        var result = ShipParameters.Parse(ValidJson.Replace("\"sideGrip\"", $"\"{name}\""));

        Assert.Equal(expected, result.Value?.AssistMode);
    }

    [Theory]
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
    [InlineData("\"autocannon\", \"beam\"", "\"autocannon\"")]
    [InlineData("\"autocannon\", \"beam\"", "\"a\", \"b\", \"c\", \"d\", \"e\"")]
    [InlineData("\"beam\" ]", "null ]")]
    [InlineData("\"beam\" ]", "\" \" ]")]
    [InlineData("\"hullPoints\": 80", "\"hullPoints\": 0")]
    [InlineData("\"hullPoints\": 80,", "")]
    [InlineData("\"shield\": {", "\"shield\": null, \"unused\": {")]
    [InlineData("\"shield\": {", "\"unused\": {")]
    [InlineData("\"energyPerSecond\": 12", "\"energyPerSecond\": 0")]
    [InlineData("\"energyPerDamage\": 1.5", "\"energyPerDamage\": -1")]
    [InlineData("\"radius\": 28", "\"radius\": 20")]
    [InlineData(", \"radius\": 28", "")]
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
    [InlineData("\"pods\": [", "\"unused\": [")]
    [InlineData("\"pods\": [", "\"pods\": null, \"unused\": [")]
    [InlineData(", { \"x\": -6, \"y\": 5 } ]", " ]")]
    [InlineData("{ \"x\": -6, \"y\": -5 }", "null")]
    [InlineData("{ \"x\": -6, \"y\": -5 }", "{ \"x\": -6, \"y\": -20 }")]
    [InlineData("\"engine\": { \"x\": -6, \"y\": 0 }", "\"engine\": null")]
    [InlineData("\"engine\": { \"x\": -6, \"y\": 0 }", "\"engine\": { \"x\": -12, \"y\": 0 }")]
    [InlineData("\"engine\": { \"x\": -6, \"y\": 0 }", "\"engine\": { \"x\": -6 }")]
    [InlineData("\"thrusters\": [", "\"thrusters\": null, \"unused\": [")]
    [InlineData("{ \"x\": 8, \"y\": 2 }", "{ \"x\": 8, \"y\": -1 }")]
    [InlineData("{ \"x\": 8, \"y\": 2 }", "{ \"x\": 30, \"y\": 2 }")]
    public void Bad_or_missing_values_return_an_error_instead_of_throwing(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = ShipParameters.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Unusable_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = ShipParameters.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }
}

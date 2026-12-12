using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class ArenaLayoutTests
{
    private const string ValidJson = """
        {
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
          "drones": [
            { "x": 300, "y": 300, "radius": 15, "hull": 20 },
            { "x": -300, "y": -300, "radius": 15, "hull": 20, "patrol": { "x": 0, "y": -400, "speed": 100 } },
            { "x": -300, "y": 400, "radius": 20, "hull": 50, "gun": { "range": 600, "windUp": 1, "cooldown": 2, "damage": 15, "roundSpeed": 500 } }
          ]
        }
        """;

    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = ArenaLayout.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(2000, result.Value!.Radius);
        Assert.Equal(0.4, result.Value.Bounce);
        Assert.Equal([new Asteroid(500, -300, 80), new Asteroid(-900, 100, 120)], result.Value.Asteroids);
        Assert.Equal(new DronePlacement(300, 300, 15, 20), result.Value.Drones[0]);
        Assert.Equal(new DronePatrol(0, -400, 100), result.Value.Drones[1].Patrol);
        Assert.Null(result.Value.Drones[1].Gun);
        Assert.Equal(new GunParameters(600, 1, 2, 15, 500), result.Value.Drones[2].Gun);
        Assert.Equal(new DroneKnockParameters(0.5, 3), result.Value.DroneKnock);
        Assert.Equal(25, result.Value.Pickups!.Radius);
        Assert.Equal(new PickupValues(40, 15), result.Value.Pickups.Energy);
        Assert.Equal(new PickupValues(20, 30), result.Value.Pickups.Repair);
        Assert.Equal([new PickupSpot(PickupKind.Energy, 700, 600), new PickupSpot(PickupKind.Repair, -700, -600)], result.Value.Pickups.Spots);
        Assert.Equal(new PortalRules(0, 1500, 60, 30, 2, HitResetsCharge: false), result.Value.Portal);
    }

    [Theory]
    [InlineData("\"portal\": {", "\"unused\": {")]
    [InlineData("\"portal\": {", "\"portal\": null, \"unused\": {")]
    public void An_arena_without_a_portal_is_allowed(string validText, string otherText)
    {
        var result = ArenaLayout.Parse(ValidJson.Replace(validText, otherText));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Null(result.Value!.Portal);
    }

    [Theory]
    [InlineData("\"charge\": 2", "\"charge\": 2, \"hitResetsCharge\": true", true)]
    [InlineData("\"opensAfter\": 30", "\"opensAfter\": 0", false)]
    public void The_portal_may_open_at_once_and_a_hit_may_reset_its_charge(string validText, string otherText, bool hitResets)
    {
        var result = ArenaLayout.Parse(ValidJson.Replace(validText, otherText));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(hitResets, result.Value!.Portal!.HitResetsCharge);
    }

    [Theory]
    [InlineData("\"pickups\": {", "\"unused\": {")]
    [InlineData("\"pickups\": {", "\"pickups\": null, \"unused\": {")]
    public void An_arena_without_pickups_is_allowed(string validText, string otherText)
    {
        var result = ArenaLayout.Parse(ValidJson.Replace(validText, otherText));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Null(result.Value!.Pickups);
    }

    [Fact]
    public void The_game_arena_data_is_valid()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "arena.json");

        var result = ArenaLayout.Parse(File.ReadAllText(path));

        Assert.True(result.IsSuccess, result.Error);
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

        var result = ArenaLayout.Parse(json);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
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
    public void Bad_or_missing_values_return_an_error_naming_the_arena_data(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = ArenaLayout.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena data", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Unusable_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = ArenaLayout.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Arena data", result.Error);
    }
}

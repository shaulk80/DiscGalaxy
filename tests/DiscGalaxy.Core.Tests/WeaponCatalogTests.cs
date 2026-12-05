using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

public class WeaponCatalogTests
{
    private const string ValidJson = """
        {
          "weapons": [
            {
              "id": "autocannon",
              "name": "Autocannon",
              "kind": "cannon",
              "cannon": { "reload": 0.2, "energyPerShot": 2, "damage": 5, "roundSpeed": 1100, "range": 1400 }
            },
            {
              "id": "heavyCannon",
              "name": "Heavy cannon",
              "kind": "cannon",
              "cannon": { "reload": 1, "energyPerShot": 8, "damage": 30, "roundSpeed": 700, "range": 900 }
            },
            {
              "id": "beam",
              "name": "Beam",
              "kind": "beam",
              "beam": { "range": 450, "damagePerSecond": 40, "energyPerSecond": 30 }
            },
            {
              "id": "missile",
              "name": "Blast missile",
              "kind": "missile",
              "missile": {
                "reload": 1.5, "energyPerShot": 12, "damage": 20, "blastRadius": 70,
                "speed": 700, "turnRate": 4, "range": 1200, "lockRadius": 150
              }
            }
          ]
        }
        """;

    private static WeaponCatalog Catalog => WeaponCatalog.Parse(ValidJson).Value!;

    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = WeaponCatalog.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        var autocannon = result.Value!.Weapons[0];
        Assert.Equal(new WeaponParameters("autocannon", "Autocannon", WeaponKind.Cannon, new CannonParameters(0.2, 2, 5, 1100, 1400)), autocannon);
        Assert.Equal(1400.0 / 1100, autocannon.Cannon!.RoundSeconds, 9);
        Assert.Equal(new WeaponParameters("beam", "Beam", WeaponKind.Beam, Beam: new BeamParameters(450, 40, 30)), result.Value.Weapons[2]);
        var missile = new MissileParameters(1.5, 12, 20, 70, 700, 4, 1200, 150);
        Assert.Equal(new WeaponParameters("missile", "Blast missile", WeaponKind.Missile, Missile: missile), result.Value.Weapons[3]);
        Assert.Equal(1200.0 / 700, missile.FlightSeconds, 9);
    }

    [Fact]
    public void The_game_weapon_data_is_valid_and_arms_the_game_ship()
    {
        var weapons = WeaponCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "weapons.json")));
        var ship = ShipParameters.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ship.json")));

        Assert.True(weapons.IsSuccess, weapons.Error);
        Assert.True(ship.IsSuccess, ship.Error);
        var armed = weapons.Value!.Arm(ship.Value!.Slots);
        Assert.True(armed.IsSuccess, armed.Error);
    }

    [Fact]
    public void Slots_are_armed_in_order_with_repeats()
    {
        var result = Catalog.Arm(["heavyCannon", "autocannon", "heavyCannon"]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(["heavyCannon", "autocannon", "heavyCannon"], result.Value!.Select(weapon => weapon.Id));
    }

    [Fact]
    public void A_slot_naming_an_unknown_weapon_returns_an_error_naming_it()
    {
        var result = Catalog.Arm(["autocannon", "laser"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("'laser'", result.Error);
    }

    [Fact]
    public void Free_shots_are_allowed()
    {
        var result = WeaponCatalog.Parse(ValidJson.Replace("\"energyPerShot\": 2", "\"energyPerShot\": 0"));

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
    [InlineData("\"weapons\": [", "\"unused\": [")]
    [InlineData("\"weapons\": [", "\"weapons\": null, \"unused\": [")]
    [InlineData("\"id\": \"heavyCannon\"", "\"id\": \"autocannon\"")]
    [InlineData("\"id\": \"autocannon\",", "")]
    [InlineData("\"id\": \"autocannon\"", "\"id\": \"\"")]
    [InlineData("\"name\": \"Autocannon\"", "\"name\": null")]
    [InlineData("\"kind\": \"cannon\",\n      \"cannon\"", "\"kind\": \"laser\",\n      \"cannon\"")]
    [InlineData("\"kind\": \"cannon\",\n      \"cannon\"", "\"kind\": 9,\n      \"cannon\"")]
    [InlineData("\"cannon\": { \"reload\": 0.2", "\"unused\": { \"reload\": 0.2")]
    [InlineData("\"cannon\": { \"reload\": 0.2", "\"cannon\": null, \"unused\": { \"reload\": 0.2")]
    [InlineData("\"reload\": 0.2", "\"reload\": 0")]
    [InlineData("\"energyPerShot\": 2", "\"energyPerShot\": -1")]
    [InlineData("\"damage\": 5", "\"damage\": 0")]
    [InlineData("\"roundSpeed\": 1100", "\"roundSpeed\": 0")]
    [InlineData("\"range\": 1400", "\"range\": -1")]
    [InlineData("\"range\": 1400", "\"range\": \"far\"")]
    [InlineData("\"kind\": \"beam\"", "\"kind\": \"cannon\"")]
    [InlineData("\"beam\": { \"range\"", "\"beam\": null, \"unused\": { \"range\"")]
    [InlineData("\"range\": 450", "\"range\": 0")]
    [InlineData("\"damagePerSecond\": 40", "\"damagePerSecond\": 0")]
    [InlineData("\"energyPerSecond\": 30", "\"energyPerSecond\": -1")]
    [InlineData("\"kind\": \"missile\"", "\"kind\": \"beam\"")]
    [InlineData("\"missile\": {", "\"missile\": null, \"unused\": {")]
    [InlineData("\"reload\": 1.5", "\"reload\": 0")]
    [InlineData("\"energyPerShot\": 12", "\"energyPerShot\": -1")]
    [InlineData("\"damage\": 20", "\"damage\": 0")]
    [InlineData("\"blastRadius\": 70", "\"blastRadius\": 0")]
    [InlineData("\"speed\": 700", "\"speed\": 0")]
    [InlineData("\"turnRate\": 4", "\"turnRate\": -1")]
    [InlineData("\"range\": 1200", "\"range\": 0")]
    [InlineData("\"lockRadius\": 150", "\"lockRadius\": -1")]
    [InlineData("\"lockRadius\": 150", "\"unused\": 150")]
    public void Bad_or_missing_values_return_an_error_naming_the_weapon_data(string validText, string badText)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = WeaponCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Weapon data", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{ \"weapons\": [] }")]
    [InlineData("{ \"weapons\": [ null ] }")]
    public void Unusable_json_returns_an_error_instead_of_throwing(string json)
    {
        var result = WeaponCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.StartsWith("Weapon data", result.Error);
    }
}

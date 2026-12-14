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
              "fits": ["turret"],
              "cannon": { "reload": 0.2, "energyPerShot": 2, "damage": 5, "roundSpeed": 1100, "range": 1400 }
            },
            {
              "id": "heavyCannon",
              "name": "Heavy cannon",
              "kind": "cannon",
              "fits": ["turret", "fixed"],
              "cannon": { "reload": 1, "energyPerShot": 8, "damage": 30, "roundSpeed": 700, "range": 900 }
            },
            {
              "id": "beam",
              "name": "Beam",
              "kind": "beam",
              "fits": ["turret"],
              "beam": { "range": 450, "damagePerSecond": 40, "energyPerSecond": 30 }
            },
            {
              "id": "missile",
              "name": "Blast missile",
              "kind": "missile",
              "fits": ["turret"],
              "missile": {
                "reload": 1.5, "energyPerShot": 12, "damage": 20, "blastRadius": 70,
                "speed": 700, "turnRate": 4, "range": 1200, "lockRadius": 150
              }
            }
          ]
        }
        """;

    private static WeaponCatalog Catalog => WeaponCatalog.Parse(ValidJson).Value!;

    /// <summary>The test ship with one slot per mount, in this order.</summary>
    private static ShipParameters Hull(params MountKind[] mounts)
    {
        return TestShipParameters.Default with { Slots = [.. mounts.Select(mount => new HullSlot(mount, new HullPoint(0, 0), "cannon"))] };
    }

    [Fact]
    public void Valid_json_is_parsed()
    {
        var result = WeaponCatalog.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        var weapons = result.Value!.Weapons;
        Assert.Equal([MountKind.Turret], weapons[0].Fits);
        Assert.Equal([MountKind.Turret, MountKind.Fixed], weapons[1].Fits);
        // Lists compare by reference inside a record, so each weapon is compared with its own fits list put in.
        var autocannon = new WeaponParameters("autocannon", "Autocannon", WeaponKind.Cannon, weapons[0].Fits, new CannonParameters(0.2, 2, 5, 1100, 1400));
        Assert.Equal(autocannon, weapons[0]);
        Assert.Equal(1400.0 / 1100, autocannon.Cannon!.RoundSeconds, 9);
        Assert.Equal(new WeaponParameters("beam", "Beam", WeaponKind.Beam, weapons[2].Fits, Beam: new BeamParameters(450, 40, 30)), weapons[2]);
        var missile = new MissileParameters(1.5, 12, 20, 70, 700, 4, 1200, 150);
        Assert.Equal(new WeaponParameters("missile", "Blast missile", WeaponKind.Missile, weapons[3].Fits, Missile: missile), weapons[3]);
        Assert.Equal(1200.0 / 700, missile.FlightSeconds, 9);
    }

    [Theory]
    [InlineData(MountKind.Turret, new[] { "autocannon", "heavyCannon", "beam", "missile" })]
    [InlineData(MountKind.Fixed, new[] { "heavyCannon" })]
    public void The_weapons_fitting_a_mount_keep_the_catalog_order(MountKind mount, string[] expected)
    {
        Assert.Equal(expected, Catalog.Fitting(mount).Select(weapon => weapon.Id));
    }

    [Fact]
    public void Slots_are_armed_in_order_with_the_same_weapon_in_several()
    {
        var result = Catalog.Arm(Hull(MountKind.Fixed, MountKind.Turret, MountKind.Turret), ["heavyCannon", "autocannon", "heavyCannon"]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(["heavyCannon", "autocannon", "heavyCannon"], result.Value!.Select(weapon => weapon.Id));
    }

    [Theory]
    [InlineData("autocannon,laser", "'laser'")]
    [InlineData("autocannon,beam", "'beam'")]
    [InlineData("autocannon", "2 slots")]
    [InlineData("autocannon,heavyCannon,beam", "2 slots")]
    public void Weapons_that_are_unknown_do_not_fit_or_do_not_match_the_slots_return_an_error(string weaponIds, string expected)
    {
        var result = Catalog.Arm(Hull(MountKind.Turret, MountKind.Fixed), weaponIds.Split(','));

        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Error);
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
    [InlineData("\"kind\": \"cannon\"", "\"kind\": \"laser\"")]
    [InlineData("\"kind\": \"cannon\"", "\"kind\": 9")]
    [InlineData("\"fits\": [\"turret\"],\n      \"cannon\"", "\"cannon\"")]
    [InlineData("\"fits\": [\"turret\"],\n      \"cannon\"", "\"fits\": null,\n      \"cannon\"")]
    [InlineData("\"fits\": [\"turret\"],\n      \"cannon\"", "\"fits\": [],\n      \"cannon\"")]
    [InlineData("\"fits\": [\"turret\", \"fixed\"]", "\"fits\": [\"turret\", \"wing\"]")]
    [InlineData("\"fits\": [\"turret\", \"fixed\"]", "\"fits\": [\"turret\", 5]")]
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

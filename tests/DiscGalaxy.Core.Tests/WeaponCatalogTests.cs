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
              "id": "scatter",
              "name": "Scatter gun",
              "kind": "cannon",
              "fits": ["turret"],
              "builtIn": true,
              "sound": "scatter-gun",
              "cannon": { "reload": 0.8, "energyPerShot": 8, "damage": 4, "roundSpeed": 1000, "range": 550, "pellets": 3, "spread": 0.4 }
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
              "heavy": true,
              "missile": {
                "reload": 1.5, "energyPerShot": 12, "damage": 20, "blastRadius": 70,
                "speed": 700, "turnRate": 4, "range": 1200, "lockRadius": 150, "count": 2, "spread": 0.5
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

    /// <summary>A hull with a turret in slot 1, starting with the weapon given, and a fixed mount in slot 2.</summary>
    private static ShipParameters TurretAndFixed(string firstWeapon = "cannon", bool heavyWeapons = true)
    {
        var hull = Hull(MountKind.Turret, MountKind.Fixed);
        return hull with { Slots = [hull.Slots[0] with { Weapon = firstWeapon }, hull.Slots[1]], HeavyWeapons = heavyWeapons };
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
        Assert.False(weapons[0].BuiltIn);
        Assert.False(weapons[0].Heavy);
        Assert.True(weapons[4].Heavy);
        Assert.Equal(1, autocannon.Cannon.Pellets);
        Assert.Equal(0, autocannon.Cannon.Spread);
        Assert.True(weapons[2].BuiltIn);
        Assert.Equal("scatter-gun", weapons[2].Sound);
        Assert.Null(weapons[0].Sound);
        Assert.Equal(new CannonParameters(0.8, 8, 4, 1000, 550, 3, 0.4), weapons[2].Cannon);
        Assert.Equal(new WeaponParameters("beam", "Beam", WeaponKind.Beam, weapons[3].Fits, Beam: new BeamParameters(450, 40, 30)), weapons[3]);
        var missile = new MissileParameters(1.5, 12, 20, 70, 700, 4, 1200, 150, 2, 0.5);
        Assert.Equal(new WeaponParameters("missile", "Blast missile", WeaponKind.Missile, weapons[4].Fits, Missile: missile, Heavy: true), weapons[4]);
        Assert.Equal(1200.0 / 700, missile.FlightSeconds, 9);
    }

    [Theory]
    [InlineData("cannon", 0, new[] { "autocannon", "heavyCannon", "beam", "missile" })]
    [InlineData("cannon", 1, new[] { "heavyCannon" })]
    [InlineData("scatter", 0, new[] { "scatter" })]
    [InlineData("scatter", 1, new[] { "heavyCannon" })]
    public void A_slot_offers_the_weapons_that_fit_its_mount_or_only_the_built_in_one_it_starts_with(string firstWeapon, int slot, string[] expected)
    {
        Assert.Equal(expected, Catalog.Fitting(TurretAndFixed(firstWeapon), slot).Select(weapon => weapon.Id));
    }

    [Theory]
    [InlineData(true, new[] { "autocannon", "heavyCannon", "beam", "missile" })]
    [InlineData(false, new[] { "autocannon", "heavyCannon", "beam" })]
    public void A_hull_that_takes_no_heavy_weapons_is_not_offered_them(bool heavyWeapons, string[] expected)
    {
        Assert.Equal(expected, Catalog.Fitting(TurretAndFixed(heavyWeapons: heavyWeapons), 0).Select(weapon => weapon.Id));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void A_heavy_weapon_is_armed_only_on_a_hull_that_takes_heavy_weapons(bool heavyWeapons, bool armed)
    {
        var result = Catalog.Arm(TurretAndFixed(heavyWeapons: heavyWeapons), ["missile", "heavyCannon"]);

        Assert.Equal(armed, result.IsSuccess);
        if (!armed)
        {
            Assert.Contains("heavy", result.Error);
        }
    }

    [Theory]
    [InlineData("scatter", "scatter", null)]
    [InlineData("scatter", "autocannon", "only its built-in weapon 'scatter'")]
    [InlineData("cannon", "scatter", "built into other slots")]
    public void A_built_in_weapon_is_armed_only_in_the_slot_that_starts_with_it(string firstWeapon, string picked, string? expected)
    {
        var result = Catalog.Arm(TurretAndFixed(firstWeapon), [picked, "heavyCannon"]);

        Assert.Equal(expected is null, result.IsSuccess);
        if (expected is not null)
        {
            Assert.Contains(expected, result.Error);
        }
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
    [InlineData("\"heavy\": true", "\"heavy\": \"yes\"")]
    [InlineData("\"builtIn\": true", "\"builtIn\": 1")]
    [InlineData("\"pellets\": 3", "\"pellets\": 0")]
    [InlineData("\"pellets\": 3", "\"pellets\": 2.5")]
    [InlineData("\"spread\": 0.4", "\"spread\": -0.1")]
    [InlineData("\"spread\": 0.4", "\"spread\": 3.2")]
    [InlineData("\"count\": 2", "\"count\": 0")]
    [InlineData("\"spread\": 0.5", "\"spread\": 3.5")]
    [InlineData("\"sound\": \"scatter-gun\"", "\"sound\": \" \"")]
    [InlineData("\"sound\": \"scatter-gun\"", "\"sound\": 5")]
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

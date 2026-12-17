using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A mine layer in the weapon data (decision 0038): its "mine" object and its range checks.</summary>
public class MineDataTests
{
    private const string ValidJson = """
        {
          "weapons": [
            {
              "id": "mine-layer",
              "name": "Mine layer",
              "kind": "mine",
              "fits": ["turret"],
              "mine": {
                "reload": 0.6,
                "energyPerShot": 10,
                "damage": 25,
                "blastRadius": 80,
                "armSeconds": 1.0,
                "triggerRadius": 55,
                "lifeSeconds": 12,
                "cap": 4
              }
            }
          ]
        }
        """;

    [Fact]
    public void A_mine_layer_parses_and_costs_and_reloads_per_mine()
    {
        var result = WeaponCatalog.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        var layer = result.Value!.Weapons[0];
        Assert.Equal(WeaponKind.Mine, layer.Kind);
        Assert.Equal(new MineParameters(0.6, 10, 25, 80, 1.0, 55, 12, 4), layer.Mine);
        Assert.Equal(0.6, layer.Reload);
        Assert.Equal(10, layer.EnergyCost(0.1));
        Assert.False(layer.IsHeldBeam);
    }

    [Theory]
    [InlineData("\"reload\": 0.6", "\"reload\": 0", "'weapons[0].mine.reload' must be a positive number")]
    [InlineData("\"energyPerShot\": 10", "\"energyPerShot\": -1", "'weapons[0].mine.energyPerShot' must be zero or a positive number")]
    [InlineData("\"damage\": 25", "\"damage\": 0", "'weapons[0].mine.damage' must be a positive number")]
    [InlineData("\"blastRadius\": 80", "\"blastRadius\": 0", "'weapons[0].mine.blastRadius' must be a positive number")]
    [InlineData("\"armSeconds\": 1.0", "\"armSeconds\": -0.5", "'weapons[0].mine.armSeconds' must be zero or a positive number")]
    [InlineData("\"triggerRadius\": 55", "\"triggerRadius\": 0", "'weapons[0].mine.triggerRadius' must be a positive number")]
    [InlineData("\"lifeSeconds\": 12", "\"lifeSeconds\": 1.0", "'weapons[0].mine.lifeSeconds' must be a number greater than 'armSeconds'")]
    [InlineData("\"cap\": 4", "\"cap\": 0", "'weapons[0].mine.cap' must be a number of at least 1")]
    [InlineData("\"cap\": 4", "\"unused\": 4", "Weapon data is not valid JSON")]
    [InlineData("\"kind\": \"mine\"", "\"kind\": \"cannon\"", "'weapons[0].cannon' must be an object")]
    [InlineData("\"mine\": {", "\"unusedMine\": {", "'weapons[0].mine' must be an object")]
    public void Bad_or_missing_mine_values_return_an_error_naming_them(string validText, string badText, string expected)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = WeaponCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Error);
    }
}

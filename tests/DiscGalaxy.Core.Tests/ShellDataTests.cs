using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>A shell gun in the weapon data (decision 0040): its "shell" object and its range checks.</summary>
public class ShellDataTests
{
    private const string ValidJson = """
        {
          "weapons": [
            {
              "id": "siege-cannon",
              "name": "Siege cannon",
              "kind": "shell",
              "fits": ["turret"],
              "shell": {
                "reload": 2.5,
                "energyPerShot": 20,
                "damage": 50,
                "blastRadius": 130,
                "speed": 500,
                "range": 1000,
                "armSeconds": 0.25
              }
            }
          ]
        }
        """;

    [Fact]
    public void A_shell_gun_parses_and_costs_and_reloads_per_shell()
    {
        var result = WeaponCatalog.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        var gun = result.Value!.Weapons[0];
        Assert.Equal(WeaponKind.Shell, gun.Kind);
        Assert.Equal(new ShellParameters(2.5, 20, 50, 130, 500, 1000, 0.25), gun.Shell);
        Assert.Equal(2, gun.Shell!.FlightSeconds);
        Assert.Equal(2.5, gun.Reload);
        Assert.Equal(20, gun.EnergyCost(0.1));
    }

    [Theory]
    [InlineData("\"reload\": 2.5", "\"reload\": 0", "'weapons[0].shell.reload' must be a positive number")]
    [InlineData("\"energyPerShot\": 20", "\"energyPerShot\": -1", "'weapons[0].shell.energyPerShot' must be zero or a positive number")]
    [InlineData("\"damage\": 50", "\"damage\": 0", "'weapons[0].shell.damage' must be a positive number")]
    [InlineData("\"blastRadius\": 130", "\"blastRadius\": 0", "'weapons[0].shell.blastRadius' must be a positive number")]
    [InlineData("\"speed\": 500", "\"speed\": 0", "'weapons[0].shell.speed' must be a positive number")]
    [InlineData("\"range\": 1000", "\"range\": 0", "'weapons[0].shell.range' must be a positive number")]
    [InlineData("\"armSeconds\": 0.25", "\"armSeconds\": -1", "'weapons[0].shell.armSeconds' must be zero or a positive number")]
    [InlineData("\"armSeconds\": 0.25", "\"armSeconds\": 2", "'weapons[0].shell.armSeconds' must be less than its flight")]
    [InlineData("\"shell\": {", "\"unusedShell\": {", "'weapons[0].shell' must be an object")]
    public void Bad_or_missing_shell_values_return_an_error_naming_them(string validText, string badText, string expected)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = WeaponCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Error);
    }
}

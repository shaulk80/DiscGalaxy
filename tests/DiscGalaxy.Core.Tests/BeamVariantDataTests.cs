using DiscGalaxy.Core;

namespace DiscGalaxy.Core.Tests;

/// <summary>The beam variants in the weapon data (decision 0037): a wide beam's width and a pulse beam's pulse.</summary>
public class BeamVariantDataTests
{
    private const string ValidJson = """
        {
          "weapons": [
            {
              "id": "wide",
              "name": "Wide beam",
              "kind": "beam",
              "fits": ["turret"],
              "sound": "wide-beam",
              "beam": { "range": 260, "width": 80, "damagePerSecond": 28, "energyPerSecond": 32 }
            },
            {
              "id": "pulse",
              "name": "Pulse beam",
              "kind": "beam",
              "fits": ["turret"],
              "sound": "pulse-beam",
              "beam": { "range": 900, "pulse": { "reload": 1, "damage": 26, "energyPerShot": 12 } }
            }
          ]
        }
        """;

    [Fact]
    public void A_wide_beam_and_a_pulse_beam_parse_and_cost_and_reload_by_their_kind()
    {
        var result = WeaponCatalog.Parse(ValidJson);

        Assert.True(result.IsSuccess, result.Error);
        var wide = result.Value!.Weapons[0];
        var pulse = result.Value.Weapons[1];
        Assert.Equal(new BeamParameters(260, 28, 32, 80), wide.Beam);
        Assert.Equal(new BeamParameters(900, Pulse: new PulseParameters(1, 26, 12)), pulse.Beam);
        Assert.True(wide.IsHeldBeam);
        Assert.False(pulse.IsHeldBeam);
        Assert.Equal(0, wide.Reload);
        Assert.Equal(1, pulse.Reload);
        Assert.Equal(3.2, wide.EnergyCost(0.1), 9);
        Assert.Equal(12, pulse.EnergyCost(0.1));
        Assert.Equal(2.8, wide.Beam!.Damage(0.1), 9);
        Assert.Equal(26, pulse.Beam!.Damage(0.1));
    }

    [Theory]
    [InlineData("\"width\": 80", "\"width\": -1", "'weapons[0].beam.width' must be zero or a positive number")]
    [InlineData("\"damagePerSecond\": 28, ", "", "'weapons[0].beam.damagePerSecond' must be a positive number")]
    [InlineData("\"energyPerSecond\": 32", "\"unused\": 32", "'weapons[0].beam.energyPerSecond' must be zero or a positive number")]
    [InlineData("\"range\": 900,", "\"range\": 900, \"damagePerSecond\": 5,", "'weapons[1].beam' fires pulses, so it takes no")]
    [InlineData("\"reload\": 1", "\"reload\": 0", "'weapons[1].beam.pulse.reload' must be a positive number")]
    [InlineData("\"damage\": 26", "\"damage\": 0", "'weapons[1].beam.pulse.damage' must be a positive number")]
    [InlineData("\"energyPerShot\": 12", "\"energyPerShot\": -1", "'weapons[1].beam.pulse.energyPerShot' must be zero or a positive number")]
    [InlineData("\"energyPerShot\": 12", "\"unused\": 12", "Weapon data is not valid JSON")]
    public void Bad_or_missing_beam_variant_values_return_an_error_naming_them(string validText, string badText, string expected)
    {
        var json = ValidJson.Replace(validText, badText);
        Assert.NotEqual(ValidJson, json);

        var result = WeaponCatalog.Parse(json);

        Assert.False(result.IsSuccess);
        Assert.Contains(expected, result.Error);
    }
}

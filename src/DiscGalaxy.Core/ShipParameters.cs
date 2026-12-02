using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Tuning values of a ship. They are loaded from a data file (game/data/ship.json), never written in code.
/// </summary>
/// <param name="Acceleration">Speed gained per second at full thrust.</param>
/// <param name="MaxSpeed">Speed limit.</param>
/// <param name="TurnRate">Radians per second at full turn input.</param>
/// <param name="Damping">Fraction of speed lost per second with no thrust (0 keeps drifting forever).</param>
public sealed record ShipParameters(
    [property: JsonPropertyName("acceleration")] double Acceleration,
    [property: JsonPropertyName("maxSpeed")] double MaxSpeed,
    [property: JsonPropertyName("turnRate")] double TurnRate,
    [property: JsonPropertyName("damping")] double Damping)
{
    public static Result<ShipParameters> Parse(string json)
    {
        ShipParameters? parameters;
        try
        {
            parameters = JsonSerializer.Deserialize<ShipParameters>(json);
        }
        catch (JsonException exception)
        {
            return Result<ShipParameters>.Fail($"Ship data is not valid JSON: {exception.Message}");
        }

        if (parameters is null)
        {
            return Result<ShipParameters>.Fail("Ship data is empty.");
        }

        return parameters.Validate();
    }

    private Result<ShipParameters> Validate()
    {
        if (!IsPositive(Acceleration))
        {
            return Result<ShipParameters>.Fail("Ship data: 'acceleration' must be a positive number.");
        }

        if (!IsPositive(MaxSpeed))
        {
            return Result<ShipParameters>.Fail("Ship data: 'maxSpeed' must be a positive number.");
        }

        if (!IsPositive(TurnRate))
        {
            return Result<ShipParameters>.Fail("Ship data: 'turnRate' must be a positive number.");
        }

        if (!double.IsFinite(Damping) || Damping < 0)
        {
            return Result<ShipParameters>.Fail("Ship data: 'damping' must be zero or a positive number.");
        }

        return Result<ShipParameters>.Ok(this);
    }

    private static bool IsPositive(double value)
    {
        return double.IsFinite(value) && value > 0;
    }
}

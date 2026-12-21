using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Where one shell of a mortar's salvo is meant to land, seen from the ship as the shell is lobbed: an entry of
/// <see cref="MortarParameters.Spots"/> in game/data/enemies.json. A ship that circles gets off its present path by an
/// angle that depends on how hard it steers, hardly on its speed, so a spot beside the path is given as an angle too.
/// </summary>
/// <param name="Lead">How much of the ship's motion until the burst it counts in, 0 to 1: 0 is where the ship is, 1 where a ship that flies straight on will be.</param>
/// <param name="Turn">Radians that motion is turned to the ship's right, negative to its left, less than a quarter turn; left out, the spot lies on the path.</param>
/// <param name="Apart">For a spot with a <paramref name="Turn"/>, the least pixels it lies beside the path, for a ship too slow for the turn to show; left out, 0.</param>
/// <param name="Ahead">The least pixels the spot lies along the path, for a ship too slow for the lead to show: a still ship is shelled where it would start to; left out, 0.</param>
public sealed record MortarSpot(
    [property: JsonPropertyName("lead"), JsonRequired] double Lead,
    [property: JsonPropertyName("turn")] double Turn = 0,
    [property: JsonPropertyName("apart")] double Apart = 0,
    [property: JsonPropertyName("ahead")] double Ahead = 0)
{
    /// <summary>From the ship to the spot.</summary>
    /// <param name="path">Unit vector along the ship's path.</param>
    /// <param name="distance">Pixels along the path the ship flies until the burst.</param>
    public Vec2 Offset(Vec2 path, double distance)
    {
        var flown = distance * Lead;
        var along = Math.Max(Ahead, flown * Math.Cos(Turn));
        var beside = Math.Max(Apart, flown * Math.Sin(Math.Abs(Turn))) * Math.Sign(Turn);
        return (path * along) + (path.Rotated(Math.PI / 2) * beside);
    }

    /// <param name="name">How error messages name this entry, such as "enemies[3].mortar.spots[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Fraction($"{name}.lead", Lead)
            ?? TurnError($"{name}.turn")
            ?? DataChecks.NonNegative($"{name}.apart", Apart)
            ?? (Apart == 0 || Turn != 0 ? null : $"'{name}.apart' needs a 'turn', which says to which side.")
            ?? DataChecks.NonNegative($"{name}.ahead", Ahead);
    }

    private string? TurnError(string name)
    {
        if (double.IsFinite(Turn) && Math.Abs(Turn) < Math.PI / 2)
        {
            return null;
        }

        return $"'{name}' must be a number between minus and plus a quarter turn (pi / 2).";
    }
}

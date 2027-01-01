using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// How the hull bars below the ships look (<see cref="HullBar"/>), from game/data/art/hull-bar.json (decisions 0049 and
/// 0064). A bar of an enemy that is repaired has the shared color of repairs (<see cref="ArtColors.Repair"/>). Strengths are
/// opacities from 0 to 1, lengths are pixels.
/// </summary>
/// <param name="Target">The hull left of a practice target or an enemy.</param>
/// <param name="Player">The hull left of the player's ship.</param>
/// <param name="PlayerLow">The same once it is low (<see cref="HullBar.IsLow"/>).</param>
/// <param name="Strength">The part of the bar that shows the hull left.</param>
/// <param name="LostStrength">The rest of the bar, the hull lost, in the same color.</param>
/// <param name="Backing">The dark backing behind the whole bar, for bright ground.</param>
/// <param name="Width">The bar's length as a share of the ship's width, the circle around its hull.</param>
/// <param name="MaxLength">The longest a bar gets, however wide the ship.</param>
/// <param name="Height">How thick the bar is.</param>
/// <param name="Gap">From the circle around the hull down to the bar.</param>
public sealed record HullBarLook(
    [property: JsonPropertyName("target"), JsonRequired] IReadOnlyList<double> Target,
    [property: JsonPropertyName("player"), JsonRequired] IReadOnlyList<double> Player,
    [property: JsonPropertyName("playerLow"), JsonRequired] IReadOnlyList<double> PlayerLow,
    [property: JsonPropertyName("strength"), JsonRequired] double Strength,
    [property: JsonPropertyName("lostStrength"), JsonRequired] double LostStrength,
    [property: JsonPropertyName("backing"), JsonRequired] double Backing,
    [property: JsonPropertyName("width"), JsonRequired] double Width,
    [property: JsonPropertyName("maxLength"), JsonRequired] double MaxLength,
    [property: JsonPropertyName("height"), JsonRequired] double Height,
    [property: JsonPropertyName("gap"), JsonRequired] double Gap)
{
    /// <summary>How long the whole bar is, the hull left and the hull lost.</summary>
    /// <param name="radius">How far the ship's hull reaches from its center (<see cref="HullBar.Radius"/>).</param>
    public double Length(double radius)
    {
        return Math.Min(2 * radius * Width, MaxLength);
    }

    internal string? Error()
    {
        return DataChecks.Color("target", Target)
            ?? DataChecks.Color("player", Player)
            ?? DataChecks.Color("playerLow", PlayerLow)
            ?? DataChecks.Fraction("strength", Strength)
            ?? DataChecks.Fraction("lostStrength", LostStrength)
            ?? DataChecks.Fraction("backing", Backing)
            ?? DataChecks.Positive("width", Width)
            ?? DataChecks.Positive("maxLength", MaxLength)
            ?? DataChecks.Positive("height", Height)
            ?? DataChecks.NonNegative("gap", Gap);
    }
}

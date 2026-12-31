using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// Which debris of an arena is loose and how it moves (<see cref="LooseDebris"/>, decision 0069): the "loose" object of an
/// arena file (game/data/arenas). An arena without it has only fixed debris.
/// </summary>
/// <param name="Radius">Pieces up to this radius are loose and light (<see cref="DebrisPiece.Around"/>); larger ones are heavy (<paramref name="Heavy"/>) or fixed.</param>
/// <param name="Mass">
/// Mass of a piece of that radius as a share of the balanced hull's: what a ship feels when it bumps one. A smaller piece
/// weighs less by the square of its radius.
/// </param>
/// <param name="Drag">Fraction of its speed a piece loses per second, as an exponential decay, until it lies still again.</param>
/// <param name="MaxSpeed">No bump, hit or blast makes a piece faster than this.</param>
/// <param name="Spin">Radians per second a piece turns at that speed; a slower or a heavy one turns less.</param>
/// <param name="HitPush">Speed one point of a shot's damage gives a piece of the largest radius; a lighter one gets more.</param>
/// <param name="BlastPush">Speed a blast right beside it gives a piece of the largest radius, down to none at the blast's edge.</param>
/// <param name="BranchPush">Share of its own speed at which a thrown branch knocks a light piece out of its way (<see cref="LooseDebris.Swept"/>).</param>
/// <param name="Heavy">The larger loose pieces, which hardly give way; left out or null, everything above <paramref name="Radius"/> is fixed.</param>
public sealed record LooseRules(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("mass"), JsonRequired] double Mass,
    [property: JsonPropertyName("drag"), JsonRequired] double Drag,
    [property: JsonPropertyName("maxSpeed"), JsonRequired] double MaxSpeed,
    [property: JsonPropertyName("spin"), JsonRequired] double Spin,
    [property: JsonPropertyName("hitPush"), JsonRequired] double HitPush,
    [property: JsonPropertyName("blastPush"), JsonRequired] double BlastPush,
    [property: JsonPropertyName("branchPush"), JsonRequired] double BranchPush,
    [property: JsonPropertyName("heavy")] HeavyLooseRules? Heavy = null)
{
    /// <summary>True for a piece that moves when it is bumped, light or heavy.</summary>
    public bool IsLoose(double radius)
    {
        return radius <= (Heavy?.Radius ?? Radius);
    }

    /// <summary>True for a loose piece above the light ones' radius.</summary>
    public bool IsHeavy(double radius)
    {
        return radius > Radius && IsLoose(radius);
    }

    /// <summary>Mass of a piece as a share of the balanced hull's.</summary>
    public double MassOf(double radius)
    {
        return Heavy is { } heavy && IsHeavy(radius)
            ? heavy.Mass * SquareOf(radius / heavy.Radius)
            : Mass * SquareOf(radius / Radius);
    }

    /// <summary>How fast a piece turns as a share of a light one at the same speed: a heavy one turns less, the larger it is.</summary>
    public double TurnShareOf(double radius)
    {
        return Math.Min(1, Radius / radius);
    }

    private static double SquareOf(double size)
    {
        return size * size;
    }

    internal string? Error()
    {
        return DataChecks.Positive("loose.radius", Radius)
            ?? DataChecks.Positive("loose.mass", Mass)
            ?? DataChecks.Positive("loose.drag", Drag)
            ?? DataChecks.Positive("loose.maxSpeed", MaxSpeed)
            ?? DataChecks.NonNegative("loose.spin", Spin)
            ?? DataChecks.NonNegative("loose.hitPush", HitPush)
            ?? DataChecks.NonNegative("loose.blastPush", BlastPush)
            ?? DataChecks.Fraction("loose.branchPush", BranchPush)
            ?? Heavy?.Error(Radius);
    }
}

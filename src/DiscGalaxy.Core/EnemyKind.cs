using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One kind of enemy ship, an entry of the "enemies" list of game/data/enemies.json (decisions 0011, 0013): it flies
/// with the player's flight model on its own values, has a hull outline and hull points, a fixed forward gun, one
/// behavior (<see cref="Passes"/> or <see cref="Standoff"/>), and may have a shield over its nose. Shots, blasts and
/// bumps meet its hull outline.
/// </summary>
/// <param name="Id">How game/data/fights.json names it, such as "pirate".</param>
/// <param name="Name">How the pause marks name it.</param>
/// <param name="Hull">The hull outline (x, y corners, nose along +X): drawn, hit, and its shape against the wall and asteroids.</param>
/// <param name="HullPoints">Hull points; it breaks up when they are gone.</param>
/// <param name="Flight">Its engines, speed limit, turn rate and flight assist; it has no afterburner.</param>
/// <param name="Gun">Its gun, fixed along the nose.</param>
/// <param name="Passes">Attack passes in a swarm; given when it has no <paramref name="Standoff"/>.</param>
/// <param name="Standoff">Holding off at a middle distance; given when it has no <paramref name="Passes"/>.</param>
/// <param name="FrontShield">A shield over its nose; left out, none.</param>
/// <param name="Mass">Its mass as a share of the ship's, for a bump; left out, a practice drone's (arena.json's droneKnock.mass).</param>
public sealed record EnemyKind(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("hull"), JsonRequired] IReadOnlyList<HullPoint> Hull,
    [property: JsonPropertyName("hullPoints"), JsonRequired] double HullPoints,
    [property: JsonPropertyName("flight"), JsonRequired] FlightParameters Flight,
    [property: JsonPropertyName("gun"), JsonRequired] GunParameters Gun,
    [property: JsonPropertyName("passes")] PassBehavior? Passes = null,
    [property: JsonPropertyName("standoff")] StandoffBehavior? Standoff = null,
    [property: JsonPropertyName("frontShield")] FrontShieldParameters? FrontShield = null,
    [property: JsonPropertyName("mass")] double? Mass = null)
{
    /// <summary>The hull outline in ship coordinates (nose along +X).</summary>
    [JsonIgnore]
    public Polygon HullShape => HullPoint.Outline(Hull);

    /// <summary>How it flies and when it may fire; null only for a kind the data checks would refuse, which then sits still.</summary>
    [JsonIgnore]
    public IEnemyBehavior? Behavior => Standoff ?? (IEnemyBehavior?)Passes;

    /// <param name="name">How error messages name this entry, such as "enemies[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? HullPoint.OutlineError($"{name}.hull", Hull)
            ?? DataChecks.Positive($"{name}.hullPoints", HullPoints)
            ?? (Flight is null ? DataChecks.Missing($"{name}.flight") : Flight.Error($"{name}.flight"))
            ?? (Gun is null ? DataChecks.Missing($"{name}.gun") : Gun.Error($"{name}.gun"))
            ?? BehaviorError(name)
            ?? FrontShield?.Error($"{name}.frontShield")
            ?? (Mass is { } mass ? DataChecks.Positive($"{name}.mass", mass) : null);
    }

    private string? BehaviorError(string name)
    {
        if ((Passes is null) == (Standoff is null))
        {
            return $"'{name}' must have one behavior, 'passes' or 'standoff'.";
        }

        return Passes?.Error($"{name}.passes") ?? Standoff?.Error($"{name}.standoff");
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// One kind of enemy ship, an entry of the "enemies" list of game/data/enemies.json (decision 0011): it flies with
/// the player's flight model on its own values, has a hull outline and hull points, a fixed forward gun and a
/// behavior. Shots, blasts and bumps meet it as the circle through its farthest hull corner.
/// </summary>
/// <param name="Id">How game/data/fights.json names it, such as "pirate".</param>
/// <param name="Name">How the pause marks name it.</param>
/// <param name="Hull">The hull outline (x, y corners, nose along +X): drawn, and its shape against the wall and asteroids.</param>
/// <param name="HullPoints">Hull points; it breaks up when they are gone.</param>
/// <param name="Flight">Its engines, speed limit, turn rate and flight assist; it has no afterburner.</param>
/// <param name="Gun">Its gun, fixed along the nose.</param>
/// <param name="Behavior">How it flies and when it shoots.</param>
public sealed record EnemyKind(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("hull"), JsonRequired] IReadOnlyList<HullPoint> Hull,
    [property: JsonPropertyName("hullPoints"), JsonRequired] double HullPoints,
    [property: JsonPropertyName("flight"), JsonRequired] FlightParameters Flight,
    [property: JsonPropertyName("gun"), JsonRequired] GunParameters Gun,
    [property: JsonPropertyName("behavior"), JsonRequired] EnemyBehavior Behavior)
{
    /// <summary>The hull outline in ship coordinates (nose along +X).</summary>
    [JsonIgnore]
    public Polygon HullShape => HullPoint.Outline(Hull);

    /// <param name="name">How error messages name this entry, such as "enemies[0]".</param>
    internal string? Error(string name)
    {
        return DataChecks.Text($"{name}.id", Id)
            ?? DataChecks.Text($"{name}.name", Name)
            ?? HullPoint.OutlineError($"{name}.hull", Hull)
            ?? DataChecks.Positive($"{name}.hullPoints", HullPoints)
            ?? (Flight is null ? DataChecks.Missing($"{name}.flight") : Flight.Error($"{name}.flight"))
            ?? (Gun is null ? DataChecks.Missing($"{name}.gun") : Gun.Error($"{name}.gun"))
            ?? (Behavior is null ? DataChecks.Missing($"{name}.behavior") : Behavior.Error($"{name}.behavior"));
    }
}

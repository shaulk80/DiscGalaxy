using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The exit portal of the arena: the "portal" object of an arena file (game/data/arenas). It lies closed at its spot until
/// <see cref="OpensAfter"/> seconds of the fight have passed; then the ship flies in and stays for
/// <see cref="Charge"/> seconds to leave the fight (<see cref="PortalGate"/>). It must lie wholly inside the arena,
/// clear of the center, the asteroids, the practice drones' lanes and the pickups.
/// </summary>
/// <param name="X">Center, pixels from the arena center, positive to the right (east).</param>
/// <param name="Y">Center, pixels from the arena center, positive down (south).</param>
/// <param name="Radius">Pixels; the ship is in the portal while its center is inside this circle.</param>
/// <param name="OpensAfter">Seconds of the fight (the tactical pause left out) until the portal opens; 0 for open from the start.</param>
/// <param name="Charge">Seconds the ship must stay in the open portal to leave.</param>
/// <param name="HitResetsCharge">True when a hit on the ship (shield or hull) while it charges starts the charge again.</param>
public sealed record PortalRules(
    [property: JsonPropertyName("x"), JsonRequired] double X,
    [property: JsonPropertyName("y"), JsonRequired] double Y,
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("opensAfter"), JsonRequired] double OpensAfter,
    [property: JsonPropertyName("charge"), JsonRequired] double Charge,
    [property: JsonPropertyName("hitResetsCharge")] bool HitResetsCharge = false)
{
    [JsonIgnore]
    public Circle Shape => new(new Vec2(X, Y), Radius);

    internal string? Error(ArenaLayout arena)
    {
        return DataChecks.Finite("portal.x", X)
            ?? DataChecks.Finite("portal.y", Y)
            ?? DataChecks.Positive("portal.radius", Radius)
            ?? DataChecks.NonNegative("portal.opensAfter", OpensAfter)
            ?? DataChecks.Positive("portal.charge", Charge)
            ?? ArenaPlacement.Error("portal", Shape.Center, Radius, arena)
            ?? ArenaPlacement.HeatError("portal", Shape, arena.Star)
            ?? PickupsError(arena.Pickups);
    }

    private string? PickupsError(PickupRules? pickups)
    {
        var spot = pickups?.Spots.FirstOrDefault(spot => (spot.Center - Shape.Center).Length <= pickups.Radius + Radius);
        return spot is null ? null : $"'portal' must keep clear of the pickup at ({spot.X}, {spot.Y}).";
    }
}

using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>
/// The fight arena, loaded from game/data/arena.json (decision 0004): a round field centered on the origin, where
/// the ship starts, with a wall at its edge, and asteroids as obstacles. Wall and asteroids bounce the ship and do
/// not damage it (<see cref="ArenaCollisions"/>).
/// </summary>
/// <param name="Radius">Pixels from the center to the wall.</param>
/// <param name="Bounce">
/// Share of the speed toward the wall or an asteroid that comes back as speed away from it: 0 stops the ship
/// dead against it, 1 bounces it off at full speed. Speed along the surface is kept.
/// </param>
/// <param name="Asteroids">The asteroids; may be empty.</param>
public sealed record ArenaLayout(
    [property: JsonPropertyName("radius"), JsonRequired] double Radius,
    [property: JsonPropertyName("bounce"), JsonRequired] double Bounce,
    [property: JsonPropertyName("asteroids"), JsonRequired] IReadOnlyList<Asteroid> Asteroids)
{
    public static Result<ArenaLayout> Parse(string json)
    {
        return TuningData.Parse<ArenaLayout>(json, "Arena data", arena => arena.Error());
    }

    private string? Error()
    {
        return DataChecks.Positive("radius", Radius)
            ?? DataChecks.Fraction("bounce", Bounce)
            ?? AsteroidsError();
    }

    private string? AsteroidsError()
    {
        // "asteroids": null and null entries pass JsonRequired, so they can be null here despite the types.
        if (Asteroids is null)
        {
            return "'asteroids' must be a list.";
        }

        for (var index = 0; index < Asteroids.Count; index++)
        {
            var name = $"asteroids[{index}]";
            var error = Asteroids[index] is { } asteroid ? asteroid.Error(name, Radius) : DataChecks.Missing(name);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }
}

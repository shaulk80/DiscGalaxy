using System.Text.Json.Serialization;

namespace DiscGalaxy.Core;

/// <summary>The zoom levels of the arena camera (<see cref="CameraZoom"/>), from game/data/art/zoom.json (decisions 0049 and 0066).</summary>
/// <param name="Levels">Screen pixels per arena pixel, from the closest view, where every fight starts, to the widest.</param>
/// <param name="Rate">Per second, how fast the view eases to the level picked; see <see cref="CameraZoom.Approach"/>.</param>
public sealed record ZoomLook(
    [property: JsonPropertyName("levels"), JsonRequired] IReadOnlyList<double> Levels,
    [property: JsonPropertyName("rate"), JsonRequired] double Rate)
{
    internal string? Error()
    {
        return LevelsError() ?? DataChecks.Positive("rate", Rate);
    }

    /// <summary>"levels": null passes JsonRequired, so it can be null here despite its type.</summary>
    private string? LevelsError()
    {
        if (Levels is not { Count: > 0 })
        {
            return "'levels' must be a list of at least one number.";
        }

        for (var index = 0; index < Levels.Count; index++)
        {
            var name = $"levels[{index}]";
            if (DataChecks.Positive(name, Levels[index]) is { } error)
            {
                return error;
            }

            if (index > 0 && Levels[index] >= Levels[index - 1])
            {
                return $"'{name}' must be smaller than the level before it.";
            }
        }

        return null;
    }
}

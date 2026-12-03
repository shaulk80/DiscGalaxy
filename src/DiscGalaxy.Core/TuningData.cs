using System.Text.Json;

namespace DiscGalaxy.Core;

/// <summary>
/// Reads one tuning data file (decision 0004): JSON into a record, then the record's own range checks. Every
/// error names the file's kind, for example "Ship data: 'maxSpeed' must be a positive number."
/// </summary>
internal static class TuningData
{
    /// <param name="json">The file's text.</param>
    /// <param name="kind">What the file holds, as the error messages name it, such as "Ship data".</param>
    /// <param name="error">The record's range checks: an error message, or null when the values are usable.</param>
    public static Result<T> Parse<T>(string json, string kind, Func<T, string?> error)
        where T : class
    {
        T? data;
        try
        {
            data = JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException exception)
        {
            return Result<T>.Fail($"{kind} is not valid JSON: {exception.Message}");
        }

        if (data is null)
        {
            return Result<T>.Fail($"{kind} is empty.");
        }

        var problem = error(data);
        if (problem is not null)
        {
            return Result<T>.Fail($"{kind}: {problem}");
        }

        return Result<T>.Ok(data);
    }
}

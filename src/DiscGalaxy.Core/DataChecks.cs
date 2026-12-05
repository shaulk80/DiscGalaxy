namespace DiscGalaxy.Core;

/// <summary>
/// Range checks shared by the tuning data records; each returns an error message naming the property, or null.
/// <see cref="TuningData.Parse"/> puts the name of the data file in front of the message.
/// </summary>
internal static class DataChecks
{
    public static string? Positive(string name, double value)
    {
        if (double.IsFinite(value) && value > 0)
        {
            return null;
        }

        return $"'{name}' must be a positive number.";
    }

    public static string? NonNegative(string name, double value)
    {
        if (double.IsFinite(value) && value >= 0)
        {
            return null;
        }

        return $"'{name}' must be zero or a positive number.";
    }

    public static string? AtLeast(string name, double value, double minimum)
    {
        if (double.IsFinite(value) && value >= minimum)
        {
            return null;
        }

        return $"'{name}' must be a number of at least {minimum}.";
    }

    public static string? Finite(string name, double value)
    {
        if (double.IsFinite(value))
        {
            return null;
        }

        return $"'{name}' must be a number.";
    }

    /// <summary>A share from 0 to 1, both included.</summary>
    public static string? Fraction(string name, double value)
    {
        if (double.IsFinite(value) && value >= 0 && value <= 1)
        {
            return null;
        }

        return $"'{name}' must be a number from 0 to 1.";
    }

    /// <summary>A string with some text; "name": null passes JsonRequired, so it can be null here despite its type.</summary>
    public static string? Text(string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return $"'{name}' must be a text.";
    }

    /// <summary>
    /// The first error among a list's entries, each named like "asteroids[2]"; an entry the JSON set to null
    /// counts as missing (null entries pass JsonRequired, so they can be null here despite the types).
    /// </summary>
    public static string? Entries<T>(string name, IReadOnlyList<T> items, Func<T, string, string?> error)
        where T : class
    {
        for (var index = 0; index < items.Count; index++)
        {
            var entry = $"{name}[{index}]";
            var problem = items[index] is { } item ? error(item, entry) : Missing(entry);
            if (problem is not null)
            {
                return problem;
            }
        }

        return null;
    }

    /// <summary>A nested object that the JSON set to null (a missing one is already refused by JsonRequired).</summary>
    public static string Missing(string name)
    {
        return $"'{name}' must be an object.";
    }
}

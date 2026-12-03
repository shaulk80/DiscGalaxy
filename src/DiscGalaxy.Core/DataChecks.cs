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

    /// <summary>A nested object that the JSON set to null (a missing one is already refused by JsonRequired).</summary>
    public static string Missing(string name)
    {
        return $"'{name}' must be an object.";
    }
}

namespace DiscGalaxy.Core;

/// <summary>Range checks shared by the tuning data records; each returns an error message naming the property, or null.</summary>
internal static class DataChecks
{
    public static string? Positive(string name, double value)
    {
        if (double.IsFinite(value) && value > 0)
        {
            return null;
        }

        return $"Ship data: '{name}' must be a positive number.";
    }

    public static string? NonNegative(string name, double value)
    {
        if (double.IsFinite(value) && value >= 0)
        {
            return null;
        }

        return $"Ship data: '{name}' must be zero or a positive number.";
    }

    /// <summary>A nested object that the JSON set to null (a missing one is already refused by JsonRequired).</summary>
    public static string Missing(string name)
    {
        return $"Ship data: '{name}' must be an object.";
    }
}

namespace DiscGalaxy.Core;

/// <summary>
/// Outcome of an operation that can fail for expected reasons (bad input, missing data).
/// Carries either a value or an error message, never both.
/// </summary>
public sealed record Result<T>
{
    private Result(T? value, string? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public string? Error { get; }

    public bool IsSuccess => Error is null;

    public static Result<T> Ok(T value)
    {
        return new Result<T>(value, null);
    }

    public static Result<T> Fail(string error)
    {
        return new Result<T>(default, error);
    }
}

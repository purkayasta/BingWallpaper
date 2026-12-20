using System.Diagnostics.CodeAnalysis;

namespace BingWallpaper;

/// <summary>The outcome of a call: a value on success, an error otherwise.</summary>
public sealed record Result<T> where T : class
{
    private Result(T? value, WallpaperError? error) => (Value, Error) = (value, error);

    /// <summary>The value, or null if the call failed.</summary>
    public T? Value { get; }

    /// <summary>Why the call failed, or null if it succeeded.</summary>
    public WallpaperError? Error { get; }

    /// <summary>True when <see cref="Value"/> is set.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    /// <summary>A successful result.</summary>
    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(value, null);
    }

    /// <summary>A failed result.</summary>
    public static Result<T> Failure(WallpaperError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(null, error);
    }
}

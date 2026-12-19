using UtilityVerse.Enum;

namespace BingWallpaper;

/// <summary>What went wrong.</summary>
/// <param name="Kind">The kind of failure, for code to act on.</param>
/// <param name="Message">A description for people.</param>
/// <param name="Exception">The underlying exception when there is one, for logging.</param>
public sealed record WallpaperError(ErrorKind Kind, string Message, Exception? Exception = null);

/// <summary>Kinds of failure.</summary>
[EnumVerse]
public enum ErrorKind
{
    /// <summary>A value passed in is not allowed.</summary>
    [EnumVerseName("Invalid argument")] InvalidArgument,

    /// <summary>The wallpaper has no image of the requested orientation.</summary>
    [EnumVerseName("Image unavailable")] ImageUnavailable,

    /// <summary>The server does not have the requested file.</summary>
    [EnumVerseName("Not found")] NotFound,

    /// <summary>The server could not be reached or the connection failed.</summary>
    [EnumVerseName("Network failure")] Network,

    /// <summary>The time limit was exceeded.</summary>
    [EnumVerseName("Timed out")] Timeout,

    /// <summary>The server sent something that could not be read.</summary>
    [EnumVerseName("Invalid response")] InvalidResponse,

    /// <summary>The file could not be written.</summary>
    [EnumVerseName("File system failure")] FileSystem,

    /// <summary>The caller cancelled.</summary>
    [EnumVerseName("Cancelled")] Cancelled,

    /// <summary>Anything else.</summary>
    [EnumVerseName("Unexpected failure")] Unexpected,
}

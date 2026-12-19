using System.Diagnostics.CodeAnalysis;

namespace BingWallpaper;

/// <summary>How to download images.</summary>
public sealed record DownloadOptions
{
    /// <summary>Preferred size.</summary>
    public ImageResolution Resolution { get; init; } = ImageResolution.FullHd;

    /// <summary>Required orientation.</summary>
    public ImageOrientation Orientation { get; init; } = ImageOrientation.Landscape;

    /// <summary>How many images <see cref="IBingWallpaperService.DownloadAllAsync"/> downloads at once.</summary>
    public int MaxParallelDownloads { get; init; } = 4;

    /// <summary>
    /// The longest one image may take, from sending the request to saving the file. Each image in a batch gets
    /// its own limit. Exceeding it gives <see cref="ErrorKind.Timeout"/>.
    /// Use <see cref="Timeout.InfiniteTimeSpan"/> for no limit.
    /// </summary>
    public TimeSpan ImageTimeout { get; init; } = TimeSpan.FromSeconds(60);
}

/// <summary>The outcome of one download in a batch.</summary>
/// <param name="Wallpaper">The wallpaper.</param>
/// <param name="FilePath">Where it was saved, or null if it failed.</param>
/// <param name="Error">Why it failed, or null if it succeeded.</param>
public sealed record DownloadResult(Wallpaper Wallpaper, string? FilePath, WallpaperError? Error)
{
    /// <summary>True when the file was saved.</summary>
    [MemberNotNullWhen(true, nameof(FilePath))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;
}

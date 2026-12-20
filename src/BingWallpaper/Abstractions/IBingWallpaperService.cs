namespace BingWallpaper;

/// <summary>Fetches and downloads wallpapers.</summary>
/// <remarks>
/// Failures, including cancellation, are returned as a <see cref="WallpaperError"/> and are not thrown.
/// </remarks>
public interface IBingWallpaperService
{
    /// <summary>Gets wallpaper details, newest first.</summary>
    /// <param name="source">Where the wallpapers come from.</param>
    /// <param name="count">How many to get: up to 15 from Bing and 16 from Spotlight, which may give fewer.</param>
    /// <param name="market">Country and language of the results.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<Result<IReadOnlyList<Wallpaper>>> GetWallpapersAsync(
        WallpaperSource source,
        int count,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads one wallpaper into <paramref name="directory"/> and gives the path of the file.
    /// An existing file with the same name is kept and its path returned.
    /// </summary>
    Task<Result<string>> DownloadAsync(
        Wallpaper wallpaper,
        string directory,
        DownloadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets wallpapers and downloads them in parallel. One failed image does not stop the others: each has its own outcome.
    /// The whole call fails only for bad arguments, a failed fetch or cancellation.
    /// An exception thrown by <paramref name="progress"/> is ignored.
    /// </summary>
    Task<Result<IReadOnlyList<DownloadResult>>> DownloadAllAsync(
        WallpaperSource source,
        int count,
        string directory,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        DownloadOptions? options = null,
        IProgress<DownloadResult>? progress = null,
        CancellationToken cancellationToken = default);
}

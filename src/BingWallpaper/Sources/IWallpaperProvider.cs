namespace BingWallpaper;

/// <summary>One wallpaper source. Add a source by implementing this and registering it in both installers.</summary>
internal interface IWallpaperProvider
{
    WallpaperSource Source { get; }

    int MaxCount { get; }

    Task<IReadOnlyList<Wallpaper>> GetAsync(int count, WallpaperMarket market, CancellationToken cancellationToken);
}

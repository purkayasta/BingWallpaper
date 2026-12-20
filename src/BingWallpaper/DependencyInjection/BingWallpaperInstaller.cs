namespace BingWallpaper;

/// <summary>Creates the service without a dependency injection container.</summary>
public static class BingWallpaperInstaller
{
    private static readonly HttpClient SharedClient = new(HttpDefaults.CreateHandler());

    private static readonly HttpClient DownloadClient = new(HttpDefaults.CreateHandler()) { Timeout = Timeout.InfiniteTimeSpan };

    /// <summary>Gets a ready-to-use service.</summary>
    public static IBingWallpaperService CreateService()
        => new BingWallpaperService(
            [new BingProvider(SharedClient), new SpotlightProvider(SharedClient)],
            new FileDownloader(DownloadClient));
}

namespace BingWallpaper.UnitTests.Support;

internal static class TestService
{
    public static IBingWallpaperService Create(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler);
        return new BingWallpaperService([new BingProvider(client), new SpotlightProvider(client)], new FileDownloader(client));
    }

    public static Wallpaper Wallpaper(
        string title = "Title",
        string id = "id",
        DateOnly? date = null,
        params WallpaperImage[] images) => new()
        {
            Id = id,
            Source = WallpaperSource.Bing,
            Market = WallpaperMarket.UnitedStates,
            Title = title,
            Date = date,
            Images = images.Length > 0 ? images : [Image()],
        };

    public static WallpaperImage Image(
        ImageResolution resolution = ImageResolution.FullHd,
        ImageOrientation orientation = ImageOrientation.Landscape,
        int width = 1920,
        int height = 1080)
        => new(resolution, orientation, width, height, new Uri($"https://images.test/{width}x{height}.jpg"));
}

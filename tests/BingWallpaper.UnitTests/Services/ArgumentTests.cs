using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Services;

public sealed class ArgumentTests
{
    private readonly StubHttpMessageHandler _handler = new(FakeBing.PagesAndImages);

    [Theory]
    [InlineData(WallpaperSource.Bing, 0, WallpaperMarket.UnitedStates)]
    [InlineData(WallpaperSource.Bing, 16, WallpaperMarket.UnitedStates)]
    [InlineData(WallpaperSource.Spotlight, 0, WallpaperMarket.UnitedStates)]
    [InlineData(WallpaperSource.Spotlight, 17, WallpaperMarket.UnitedStates)]
    [InlineData((WallpaperSource)99, 1, WallpaperMarket.UnitedStates)]
    [InlineData(WallpaperSource.Bing, 1, (WallpaperMarket)99)]
    public async Task GetWallpapers_BadArgument_FailsWithoutARequest(WallpaperSource source, int count, WallpaperMarket market)
    {
        var result = await TestService.Create(_handler).GetWallpapersAsync(
            source, count, market, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidArgument, result.Error.Kind);
        Assert.Empty(_handler.Requests);
    }

    public static TheoryData<string, DownloadOptions> BadDownloadArguments => new()
    {
        { "", new DownloadOptions() },
        { "  ", new DownloadOptions() },
        { "out", new DownloadOptions { MaxParallelDownloads = 0 } },
        { "out", new DownloadOptions { ImageTimeout = TimeSpan.Zero } },
        { "out", new DownloadOptions { ImageTimeout = TimeSpan.MaxValue } },
        { "out", new DownloadOptions { Resolution = (ImageResolution)99 } },
        { "out", new DownloadOptions { Orientation = (ImageOrientation)99 } },
    };

    [Theory]
    [MemberData(nameof(BadDownloadArguments))]
    public async Task Download_BadArgument_FailsWithoutARequest(string directory, DownloadOptions options)
    {
        var service = TestService.Create(_handler);

        var single = await service.DownloadAsync(
            TestService.Wallpaper(), directory, options, TestContext.Current.CancellationToken);
        var batch = await service.DownloadAllAsync(
            WallpaperSource.Bing, 1, directory, options: options, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(single.IsSuccess);
        Assert.Equal(ErrorKind.InvalidArgument, single.Error.Kind);
        Assert.False(batch.IsSuccess);
        Assert.Equal(ErrorKind.InvalidArgument, batch.Error.Kind);
        Assert.Empty(_handler.Requests);
    }

    public static TheoryData<Wallpaper> IncompleteWallpapers => new()
    {
        TestService.Wallpaper() with { Id = null! },
        TestService.Wallpaper() with { Title = null! },
        TestService.Wallpaper() with { Images = null! },
        TestService.Wallpaper() with { Images = [null!] },
        TestService.Wallpaper() with { Images = [TestService.Image() with { Url = null! }] },
    };

    [Theory]
    [MemberData(nameof(IncompleteWallpapers), DisableDiscoveryEnumeration = true)]
    public async Task Download_IncompleteWallpaper_FailsWithoutARequest(Wallpaper wallpaper)
    {
        var result = await TestService.Create(_handler).DownloadAsync(
            wallpaper, "out", cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidArgument, result.Error.Kind);
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task Download_NoWallpaper_FailsWithoutARequest()
    {
        var result = await TestService.Create(_handler).DownloadAsync(
            null!, "out", cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidArgument, result.Error.Kind);
        Assert.Empty(_handler.Requests);
    }
}

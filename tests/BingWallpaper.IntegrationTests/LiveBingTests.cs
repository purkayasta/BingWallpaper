namespace BingWallpaper.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class LiveBingTests
{
    private readonly IBingWallpaperService _service = BingWallpaperInstaller.CreateService();

    [Fact]
    public async Task GetWallpapers_Fifteen_ReturnsFifteenDifferentDays()
    {
        var result = await _service.GetWallpapersAsync(
            WallpaperSource.Bing, 15, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(15, result.Value.Count);
        Assert.Distinct(result.Value.Select(wallpaper => wallpaper.Id));
        Assert.All(result.Value, wallpaper => Assert.NotNull(wallpaper.Date));
        Assert.Distinct(result.Value.Select(wallpaper => wallpaper.Date));
    }

    public static TheoryData<WallpaperMarket> Markets => [.. WallpaperMarket.ToValuesList()];

    [Theory]
    [MemberData(nameof(Markets))]
    public async Task GetWallpapers_EveryMarket_ReturnsTitledImages(WallpaperMarket market)
    {
        var result = await _service.GetWallpapersAsync(
            WallpaperSource.Bing, 3, market, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(3, result.Value.Count);
        Assert.All(result.Value, wallpaper =>
        {
            Assert.NotEmpty(wallpaper.Title);
            Assert.NotEqual("Info", wallpaper.Title);
            Assert.Equal(4, wallpaper.Images.Count);
        });
    }

    [Theory]
    [InlineData(ImageResolution.Hd, ImageOrientation.Landscape, 1366, 768)]
    [InlineData(ImageResolution.FullHd, ImageOrientation.Landscape, 1920, 1080)]
    [InlineData(ImageResolution.UltraHd, ImageOrientation.Landscape, 3840, 2160)]
    [InlineData(ImageResolution.FullHd, ImageOrientation.Portrait, 1080, 1920)]
    public async Task Download_EachSize_SavesAJpegOfThatSize(
        ImageResolution resolution, ImageOrientation orientation, int width, int height)
    {
        using var directory = new TempDirectory();
        var wallpapers = await _service.GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);
        var options = new DownloadOptions { Resolution = resolution, Orientation = orientation };

        Assert.True(wallpapers.IsSuccess, wallpapers.Error?.Message);
        var result = await _service.DownloadAsync(
            wallpapers.Value[0], directory.Path, options, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal((width, height), Jpeg.ReadSize(result.Value));
    }

    [Fact]
    public async Task DownloadAll_Fifteen_SavesFifteenFiles()
    {
        using var directory = new TempDirectory();

        var result = await _service.DownloadAllAsync(
            WallpaperSource.Bing,
            15,
            directory.Path,
            WallpaperMarket.Japan,
            new DownloadOptions { Resolution = ImageResolution.Hd },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.All(result.Value, item => Assert.True(item.IsSuccess, item.Error?.Message));
        Assert.Equal(15, Directory.GetFiles(directory.Path).Length);
    }
}

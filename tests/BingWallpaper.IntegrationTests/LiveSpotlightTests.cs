using Microsoft.Extensions.DependencyInjection;

namespace BingWallpaper.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class LiveSpotlightTests
{
    private readonly IBingWallpaperService _service = BingWallpaperInstaller.CreateService();

    public static TheoryData<WallpaperMarket> Markets
        => [.. WallpaperMarket.ToValuesList().Where(market => market != WallpaperMarket.Russia)];

    [Theory]
    [MemberData(nameof(Markets))]
    public async Task GetWallpapers_Market_ReturnsTitledImagesInBothOrientations(WallpaperMarket market)
    {
        var result = await _service.GetWallpapersAsync(
            WallpaperSource.Spotlight, 4, market, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(4, result.Value.Count);
        Assert.All(result.Value, wallpaper =>
        {
            Assert.NotEmpty(wallpaper.Title);
            Assert.DoesNotContain("Windows", wallpaper.Title, StringComparison.Ordinal);
            Assert.NotNull(wallpaper.InfoLink);
            Assert.Equal(2, wallpaper.Images.Count);
        });
    }

    [Fact]
    public async Task GetWallpapers_Sixteen_ReturnsDifferentImages()
    {
        var result = await _service.GetWallpapersAsync(
            WallpaperSource.Spotlight, 16, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.InRange(result.Value.Count, 8, 16);
        Assert.Distinct(result.Value.Select(wallpaper => wallpaper.Id));
    }

    [Theory]
    [InlineData(ImageOrientation.Landscape, 3840, 2160)]
    [InlineData(ImageOrientation.Portrait, 1080, 1920)]
    public async Task Download_EachOrientation_SavesAJpegOfThatSize(ImageOrientation orientation, int width, int height)
    {
        using var directory = new TempDirectory();
        var wallpapers = await _service.GetWallpapersAsync(
            WallpaperSource.Spotlight, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(wallpapers.IsSuccess, wallpapers.Error?.Message);
        var result = await _service.DownloadAsync(
            wallpapers.Value[0], directory.Path, new DownloadOptions { Orientation = orientation },
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal((width, height), Jpeg.ReadSize(result.Value));
    }

    [Fact]
    public async Task AddBingWallpaper_ResolvedService_GetsSpotlightImages()
    {
        await using var provider = new ServiceCollection().AddBingWallpaper().BuildServiceProvider(validateScopes: true);

        var result = await provider.GetRequiredService<IBingWallpaperService>().GetWallpapersAsync(
            WallpaperSource.Spotlight, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Single(result.Value);
    }
}

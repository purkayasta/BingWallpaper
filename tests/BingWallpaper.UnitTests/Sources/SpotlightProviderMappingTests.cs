using System.Text.Json;
using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Sources;

public sealed class SpotlightProviderMappingTests
{
    [Fact]
    public async Task GetWallpapers_Item_MapsEveryField()
    {
        var wallpaper = await GetOne(FakeSpotlight.Ad(1));

        Assert.Equal("entity1", wallpaper.Id);
        Assert.Equal(WallpaperSource.Spotlight, wallpaper.Source);
        Assert.Equal(WallpaperMarket.UnitedStates, wallpaper.Market);
        Assert.Equal("Title 1", wallpaper.Title);
        Assert.Equal("Description 1", wallpaper.Description);
        Assert.Equal("© Author 1", wallpaper.Copyright);
        Assert.Null(wallpaper.Date);
        Assert.Equal("https://www.bing.com/spotlight?spotlightid=1", wallpaper.InfoLink?.AbsoluteUri);
        Assert.Equal(
            [
                (ImageResolution.UltraHd, ImageOrientation.Landscape, 3840, 2160, "https://images.test/1_3840x2160.jpg"),
                (ImageResolution.FullHd, ImageOrientation.Portrait, 1080, 1920, "https://images.test/1_1080x1920.jpg"),
            ],
            wallpaper.Images.Select(image =>
                (image.Resolution, image.Orientation, image.Width, image.Height, image.Url.AbsoluteUri)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Windows Spotlight")]
    [InlineData("Windows স্পটলাইট")]
    [InlineData("تسليط الضوء من النوافذ")]
    public async Task GetWallpapers_PlaceholderTitle_UsesTheFirstLineOfTheHoverText(string title)
    {
        var wallpaper = await GetOne(FakeSpotlight.Ad(1, title: title, hoverText: "Forth Bridge\r\n© Jane"));

        Assert.Equal("Forth Bridge", wallpaper.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("© Jane\r\nRight-click to learn more")]
    public async Task GetWallpapers_PlaceholderTitleWithoutACaption_LeavesTheTitleEmpty(string hoverText)
    {
        var wallpaper = await GetOne(FakeSpotlight.Ad(1, title: "Windows Spotlight", hoverText: hoverText));

        Assert.Empty(wallpaper.Title);
    }

    [Theory]
    [InlineData("https://www.bing.com/a", "https://www.bing.com/a")]
    [InlineData("MICROSOFT-EDGE:https://www.bing.com/a", "https://www.bing.com/a")]
    [InlineData("microsoft-edge:javascript:alert(1)", null)]
    [InlineData("ms-settings:personalization", null)]
    [InlineData("", null)]
    public async Task GetWallpapers_Link_KeepsOnlyWebAddresses(string link, string? expected)
    {
        var wallpaper = await GetOne(FakeSpotlight.Ad(1, link: link));

        Assert.Equal(expected, wallpaper.InfoLink?.AbsoluteUri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/relative.jpg")]
    [InlineData("file:///etc/hosts")]
    public async Task GetWallpapers_UnusableAsset_LeavesThatOrientationOut(string asset)
    {
        var wallpaper = await GetOne(FakeSpotlight.Ad(1, portrait: asset));

        Assert.Equal(ImageOrientation.Landscape, Assert.Single(wallpaper.Images).Orientation);
    }

    [Fact]
    public async Task GetWallpapers_NoEntityId_UsesTheFileNameOfTheImage()
    {
        var wallpaper = await GetOne(FakeSpotlight.Ad(1, entityId: ""));

        Assert.Equal("1_3840x2160", wallpaper.Id);
    }

    [Fact]
    public async Task GetWallpapers_ItemsWithNothingToShow_AreSkipped()
    {
        var handler = new StubHttpMessageHandler(_ => FakeSpotlight.Items(
            "", "{}", """{"ad":{"entityId":"a","title":"No images"}}"""));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Empty(result.Value);
    }

    [Theory]
    [InlineData(ImageOrientation.Landscape, "3840x2160")]
    [InlineData(ImageOrientation.Portrait, "1080x1920")]
    public async Task DownloadAll_Orientation_SavesThatImageWhateverTheResolution(
        ImageOrientation orientation, string size)
    {
        using var directory = new TempDirectory();
        var handler = new StubHttpMessageHandler(request => request.RequestUri!.Host == "images.test"
            ? FakeBing.Bytes()
            : FakeSpotlight.Batch(FakeSpotlight.Ad(1)));
        var options = new DownloadOptions { Resolution = ImageResolution.Hd, Orientation = orientation };

        var result = await TestService.Create(handler).DownloadAllAsync(
            WallpaperSource.Spotlight, 1, directory.Path, options: options,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal($"entity1_en-US_Title-1_{size}.jpg", Path.GetFileName(Assert.Single(result.Value).FilePath));
        Assert.Contains(handler.Requests, url => url.AbsolutePath == $"/1_{size}.jpg");
    }

    [Fact]
    public async Task GetWallpapers_OneUnreadableItem_KeepsTheOthers()
    {
        var first = JsonSerializer.Serialize(new { ad = FakeSpotlight.Ad(1) });
        var second = JsonSerializer.Serialize(new { ad = FakeSpotlight.Ad(2) });
        var handler = new StubHttpMessageHandler(_ => FakeSpotlight.Items("not json", first, "{", second));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, 2, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["entity1", "entity2"], result.Value.Select(item => item.Id));
    }

    private static async Task<Wallpaper> GetOne(object ad)
    {
        var handler = new StubHttpMessageHandler(_ => FakeSpotlight.Batch(ad));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        return Assert.Single(result.Value);
    }
}

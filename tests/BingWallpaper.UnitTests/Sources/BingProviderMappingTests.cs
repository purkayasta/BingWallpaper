using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Sources;

public sealed class BingProviderMappingTests
{
    [Fact]
    public async Task GetWallpapers_SavedBingResponse_MapsEveryField()
    {
        var body = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "bing-en-US.json"), TestContext.Current.CancellationToken);
        var handler = new StubHttpMessageHandler(_ => FakeBing.Raw(body));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 8, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(8, result.Value.Count);
        var first = result.Value[0];
        Assert.Equal("884788b48768c36aa1e6372be812429a", first.Id);
        Assert.Equal("A black and white winter", first.Title);
        Assert.Equal("Two giant pandas climbing a tree, Sichuan, China", first.Description);
        Assert.Equal("© Juan Carlos Munoz/Minden", first.Copyright);
        Assert.Equal(new DateOnly(2026, 12, 19), first.Date);
        Assert.Equal("https", first.InfoLink?.Scheme);
        Assert.Equal(
            [
                (ImageResolution.Hd, ImageOrientation.Landscape, 1366, 768),
                (ImageResolution.FullHd, ImageOrientation.Landscape, 1920, 1080),
                (ImageResolution.UltraHd, ImageOrientation.Landscape, 3840, 2160),
                (ImageResolution.FullHd, ImageOrientation.Portrait, 1080, 1920),
            ],
            first.Images.Select(image => (image.Resolution, image.Orientation, image.Width, image.Height)));
        Assert.StartsWith("https://www.bing.com/th?id=OHR.", first.Images[2].Url.AbsoluteUri, StringComparison.Ordinal);
        Assert.EndsWith("_UHD.jpg", first.Images[2].Url.AbsoluteUri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Info")]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetWallpapers_PlaceholderTitle_UsesTheCaption(string title)
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Json(FakeBing.Image(0, title, "Pandas (© Jane)")));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal("Pandas", Assert.Single(result.Value).Title);
    }

    [Theory]
    [InlineData("Pandas, China (© Jane Doe)", "Pandas, China", "© Jane Doe")]
    [InlineData("パンダ、中国 （© Jane Doe）", "パンダ、中国", "© Jane Doe")]
    [InlineData("Pandas (bears) in snow (© Jane/Getty)", "Pandas (bears) in snow", "© Jane/Getty")]
    [InlineData("Pandas (© Jane Doe/Agency (UK))", "Pandas", "© Jane Doe/Agency (UK)")]
    [InlineData("Pandas without a credit", "Pandas without a credit", "Pandas without a credit")]
    public async Task GetWallpapers_Copyright_SplitsCaptionAndCredit(string text, string description, string credit)
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Json(FakeBing.Image(0, copyright: text)));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        var wallpaper = Assert.Single(result.Value);
        Assert.Equal(description, wallpaper.Description);
        Assert.Equal(credit, wallpaper.Copyright);
    }

    [Theory]
    [InlineData("not-a-date", "javascript:alert(1)")]
    [InlineData("20261340", "/search?q=relative")]
    [InlineData("", null)]
    public async Task GetWallpapers_BadDateAndLink_LeavesThemNull(string date, string? link)
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Json(FakeBing.Image(0, startDate: date, link: link)));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        var wallpaper = Assert.Single(result.Value);
        Assert.Null(wallpaper.Date);
        Assert.Null(wallpaper.InfoLink);
    }
}

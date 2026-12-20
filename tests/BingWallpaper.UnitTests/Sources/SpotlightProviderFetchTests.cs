using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Sources;

public sealed class SpotlightProviderFetchTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(16, 4)]
    public async Task GetWallpapers_Count_CallsUntilItIsMet(int count, int calls)
    {
        var handler = new StubHttpMessageHandler(FakeSpotlight.Sequence(
            () => FakeSpotlight.Page(0),
            () => FakeSpotlight.Page(4),
            () => FakeSpotlight.Page(8),
            () => FakeSpotlight.Page(12)));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, count, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(Enumerable.Range(0, count).Select(id => $"entity{id}"), result.Value.Select(item => item.Id));
        Assert.Equal(calls, handler.Requests.Count);
    }

    [Fact]
    public async Task GetWallpapers_Market_IsSentAsCountryAndLocale()
    {
        var handler = new StubHttpMessageHandler(_ => FakeSpotlight.Page(0));

        await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, 1, WallpaperMarket.Japan, TestContext.Current.CancellationToken);

        var url = Assert.Single(handler.Requests);
        Assert.Equal("fd.api.iris.microsoft.com", url.Host);
        Assert.Equal("?placement=88000820&bcnt=4&country=JP&locale=ja-JP&fmt=json", url.Query);
    }

    [Fact]
    public async Task GetWallpapers_RepeatedImages_AreDroppedAndTheCallsAreLimited()
    {
        var handler = new StubHttpMessageHandler(_ => FakeSpotlight.Page(0));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, 16, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["entity0", "entity1", "entity2", "entity3"], result.Value.Select(item => item.Id));
        Assert.Equal(8, handler.Requests.Count);
    }
}

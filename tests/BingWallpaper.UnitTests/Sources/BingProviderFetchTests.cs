using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Sources;

public sealed class BingProviderFetchTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public async Task GetWallpapers_UpToOnePage_SendsOneRequest(int count)
    {
        var handler = new StubHttpMessageHandler(FakeBing.Page);

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, count, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(count, result.Value.Count);
        Assert.Equal($"?format=js&idx=0&n={count}&mkt=en-US", Assert.Single(handler.Requests).Query);
    }

    [Theory]
    [InlineData(9, 2)]
    [InlineData(15, 8)]
    public async Task GetWallpapers_MoreThanOnePage_RequestsFromIndexSevenAndDropsTheOverlap(int count, int secondPageSize)
    {
        var handler = new StubHttpMessageHandler(FakeBing.Page);

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, count, WallpaperMarket.Japan, TestContext.Current.CancellationToken);

        Assert.Equal(
            ["?format=js&idx=0&n=8&mkt=ja-JP", $"?format=js&idx=7&n={secondPageSize}&mkt=ja-JP"],
            handler.Requests.Select(url => url.Query).Order(StringComparer.Ordinal));
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(
            Enumerable.Range(0, count).Select(day => $"hash{day}"),
            result.Value.Select(wallpaper => wallpaper.Id));
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"images":null}""")]
    [InlineData("""{"images":[{"title":"no url"}]}""")]
    public async Task GetWallpapers_NothingUsableInResponse_ReturnsEmptyList(string body)
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Raw(body));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 3, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Empty(result.Value);
    }
}

using System.Net;
using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Sources;

public sealed class SpotlightProviderErrorTests
{
    [Fact]
    public async Task GetWallpapers_ServerErrorAndNoItems_IsAnInvalidResponse()
    {
        var handler = new StubHttpMessageHandler(_ => FakeSpotlight.Error("No eligible content."));

        var result = await Get(handler, 4);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidResponse, result.Error.Kind);
        Assert.Contains("No eligible content.", result.Error.Message, StringComparison.Ordinal);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetWallpapers_ServerErrorOnALaterCall_KeepsWhatItHas()
    {
        var handler = new StubHttpMessageHandler(FakeSpotlight.Sequence(
            () => FakeSpotlight.Page(0),
            () => FakeSpotlight.Error("Busy")));

        var result = await Get(handler, 8);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(4, result.Value.Count);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"batchrsp":{}}""")]
    [InlineData("""{"batchrsp":{"items":[]}}""")]
    public async Task GetWallpapers_NoItemsAndNoError_ReturnsAnEmptyList(string body)
    {
        var result = await Get(new StubHttpMessageHandler(_ => FakeBing.Raw(body)), 4);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Empty(result.Value);
    }

    [Theory]
    [InlineData("<html></html>")]
    [InlineData("""{"batchrsp":{"items":[{"item":"not json"}]}}""")]
    public async Task GetWallpapers_MalformedJson_IsAnInvalidResponse(string body)
    {
        var result = await Get(new StubHttpMessageHandler(_ => FakeBing.Raw(body)), 4);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidResponse, result.Error.Kind);
    }

    [Fact]
    public async Task GetWallpapers_HttpFailure_IsANetworkError()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var result = await Get(handler, 4);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Network, result.Error.Kind);
    }

    private static Task<Result<IReadOnlyList<Wallpaper>>> Get(StubHttpMessageHandler handler, int count)
        => TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Spotlight, count, cancellationToken: TestContext.Current.CancellationToken);
}

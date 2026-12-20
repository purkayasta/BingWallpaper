using System.Net;
using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Services;

public sealed class ErrorKindTests
{
    [Theory]
    [InlineData(HttpStatusCode.NotFound, ErrorKind.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError, ErrorKind.Network)]
    public async Task GetWallpapers_ErrorStatus_MapsToKind(HttpStatusCode status, ErrorKind expected)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(status));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(expected, result.Error.Kind);
        Assert.IsType<HttpRequestException>(result.Error.Exception);
    }

    [Theory]
    [InlineData(WallpaperSource.Bing)]
    [InlineData(WallpaperSource.Spotlight)]
    public async Task GetWallpapers_ConnectionFailsMidway_ReturnsNetwork(WallpaperSource source)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage
        {
            Content = new StreamContent(new ScriptedStream(_ => throw new IOException("connection reset"))),
        });

        var result = await TestService.Create(handler).GetWallpapersAsync(
            source, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Network, result.Error.Kind);
    }

    [Fact]
    public async Task GetWallpapers_UnreadableBody_ReturnsInvalidResponse()
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Raw("<html>"));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidResponse, result.Error.Kind);
    }

    [Fact]
    public async Task GetWallpapers_HttpClientTimeout_ReturnsTimeout()
    {
        var handler = new StubHttpMessageHandler(
            (_, _) => Task.FromException<HttpResponseMessage>(new TaskCanceledException()));

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Timeout, result.Error.Kind);
    }

    [Fact]
    public async Task GetWallpapers_CallerCancels_ReturnsCancelled()
    {
        var handler = new StubHttpMessageHandler(FakeBing.Page);

        var result = await TestService.Create(handler).GetWallpapersAsync(
            WallpaperSource.Bing, 1, cancellationToken: new CancellationToken(canceled: true));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Cancelled, result.Error.Kind);
    }

    [Fact]
    public async Task Download_DirectoryIsAFile_ReturnsFileSystem()
    {
        using var directory = new TempDirectory();
        var file = Path.Combine(directory.Path, "taken");
        await File.WriteAllTextAsync(file, "x", TestContext.Current.CancellationToken);
        var service = TestService.Create(new StubHttpMessageHandler(_ => FakeBing.Bytes()));

        var result = await service.DownloadAsync(
            TestService.Wallpaper(), file, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.FileSystem, result.Error.Kind);
    }
}

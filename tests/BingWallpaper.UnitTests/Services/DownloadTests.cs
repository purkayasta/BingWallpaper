using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Services;

public sealed class DownloadTests : IDisposable
{
    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task Download_NewImage_SavesItAndReturnsThePath()
    {
        var service = TestService.Create(new StubHttpMessageHandler(_ => FakeBing.Bytes()));

        var result = await service.DownloadAsync(
            TestService.Wallpaper(), _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(result.Value, Assert.Single(_directory.Files));
        Assert.Equal(FakeBing.ImageBytes, await File.ReadAllBytesAsync(result.Value, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Download_FileAlreadyThere_KeepsItWithoutARequest()
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Bytes());
        var service = TestService.Create(handler);
        var first = await service.DownloadAsync(
            TestService.Wallpaper(), _directory.Path, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(first.IsSuccess, first.Error?.Message);
        await File.WriteAllTextAsync(first.Value, "mine", TestContext.Current.CancellationToken);

        var second = await service.DownloadAsync(
            TestService.Wallpaper(), _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(first.Value, second.Value);
        Assert.Equal("mine", await File.ReadAllTextAsync(first.Value, TestContext.Current.CancellationToken));
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>Sign in</html>")]
    public async Task Download_NotAnImage_ReturnsInvalidResponseAndLeavesNoFile(string body)
    {
        var service = TestService.Create(new StubHttpMessageHandler(_ => FakeBing.Raw(body)));

        var result = await service.DownloadAsync(
            TestService.Wallpaper(), _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidResponse, result.Error.Kind);
        Assert.Empty(_directory.Files);
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, true)]
    [InlineData(new byte[] { 0xFF, 0xD8, 0x01, 0x02 }, false)]
    public async Task Download_ResponseWithoutALength_SavesOnlyACompleteImage(byte[] body, bool saved)
    {
        var service = TestService.Create(new StubHttpMessageHandler(_ => new HttpResponseMessage
        {
            Content = new StreamContent(new UnframedStream(body)),
        }));

        var result = await service.DownloadAsync(
            TestService.Wallpaper(), _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(saved, result.IsSuccess);
        Assert.Equal(saved ? null : ErrorKind.InvalidResponse, result.Error?.Kind);
        Assert.Equal(saved ? 1 : 0, _directory.Files.Length);
    }

    [Fact]
    public async Task Download_ConnectionFailsMidway_LeavesNoFile()
    {
        var service = TestService.Create(new StubHttpMessageHandler(_ => new HttpResponseMessage
        {
            Content = new StreamContent(new ScriptedStream(_ => throw new IOException("connection reset"))),
        }));

        var result = await service.DownloadAsync(
            TestService.Wallpaper(), _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Network, result.Error.Kind);
        Assert.Empty(_directory.Files);
    }

    [Fact]
    public async Task Download_ImageStallsMidway_TimesOutAndLeavesNoFile()
    {
        var service = TestService.Create(new StubHttpMessageHandler(_ => new HttpResponseMessage
        {
            Content = new StreamContent(new ScriptedStream(token => Task.Delay(Timeout.Infinite, token))),
        }));

        var result = await service.DownloadAsync(
            TestService.Wallpaper(),
            _directory.Path,
            new DownloadOptions { ImageTimeout = TimeSpan.FromMilliseconds(100) },
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Timeout, result.Error.Kind);
        Assert.Empty(_directory.Files);
    }

    [Theory]
    [InlineData(ImageResolution.Hd, "1366x768")]
    [InlineData(ImageResolution.FullHd, "1366x768")]
    [InlineData(ImageResolution.UltraHd, "3840x2160")]
    public async Task Download_ResolutionNotAvailable_UsesTheNearest(ImageResolution requested, string expectedSize)
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Bytes());
        var wallpaper = TestService.Wallpaper(images:
        [
            TestService.Image(ImageResolution.Hd, width: 1366, height: 768),
            TestService.Image(ImageResolution.UltraHd, width: 3840, height: 2160),
        ]);
        var options = new DownloadOptions { Resolution = requested };

        var result = await TestService.Create(handler).DownloadAsync(
            wallpaper, _directory.Path, options, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal($"/{expectedSize}.jpg", Assert.Single(handler.Requests).AbsolutePath);
    }

    [Fact]
    public async Task Download_OrientationNotAvailable_ReturnsImageUnavailable()
    {
        var handler = new StubHttpMessageHandler(_ => FakeBing.Bytes());

        var result = await TestService.Create(handler).DownloadAsync(
            TestService.Wallpaper(),
            _directory.Path,
            new DownloadOptions { Orientation = ImageOrientation.Portrait },
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.ImageUnavailable, result.Error.Kind);
        Assert.Empty(handler.Requests);
    }
}

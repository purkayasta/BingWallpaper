using System.Net;
using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Services;

public sealed class DownloadAllTests : IDisposable
{
    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task DownloadAll_OneImageFails_SavesTheRest()
    {
        var service = TestService.Create(new StubHttpMessageHandler(request =>
            request.RequestUri!.Query.Contains("image2_", StringComparison.Ordinal)
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : FakeBing.PagesAndImages(request)));

        var result = await service.DownloadAllAsync(
            WallpaperSource.Bing, 5, _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(4, result.Value.Count(item => item.IsSuccess));
        var failed = Assert.Single(result.Value, item => !item.IsSuccess);
        Assert.Equal("hash2", failed.Wallpaper.Id);
        Assert.Equal(ErrorKind.NotFound, failed.Error?.Kind);
        Assert.Equal(4, _directory.Files.Length);
    }

    [Fact]
    public async Task DownloadAll_ImagesFinishOutOfOrder_KeepsTheListOrder()
    {
        var service = TestService.Create(new StubHttpMessageHandler(async (request, token) =>
        {
            if (request.RequestUri!.Query.Contains("image0_", StringComparison.Ordinal))
                await Task.Delay(200, token);
            return FakeBing.PagesAndImages(request);
        }));

        var result = await service.DownloadAllAsync(
            WallpaperSource.Bing, 4, _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(["hash0", "hash1", "hash2", "hash3"], result.Value.Select(item => item.Wallpaper.Id));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task DownloadAll_ParallelLimit_IsRespected(int limit)
    {
        var running = 0;
        var most = 0;
        var gate = new Lock();
        var service = TestService.Create(new StubHttpMessageHandler(async (request, token) =>
        {
            if (request.RequestUri!.AbsolutePath == "/HPImageArchive.aspx")
                return FakeBing.Page(request);

            lock (gate)
                most = Math.Max(most, ++running);
            await Task.Delay(50, token);
            lock (gate)
                running--;

            return FakeBing.Bytes();
        }));

        await service.DownloadAllAsync(
            WallpaperSource.Bing,
            8,
            _directory.Path,
            options: new DownloadOptions { MaxParallelDownloads = limit },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(limit, most);
    }

    [Fact]
    public async Task DownloadAll_ProgressThrows_StillReturnsEveryResult()
    {
        var service = TestService.Create(new StubHttpMessageHandler(FakeBing.PagesAndImages));

        var result = await service.DownloadAllAsync(
            WallpaperSource.Bing, 3, _directory.Path, progress: new ThrowingProgress(),
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(3, result.Value.Count(item => item.IsSuccess));
        Assert.Equal(3, _directory.Files.Length);
    }

    private sealed class ThrowingProgress : IProgress<DownloadResult>
    {
        public void Report(DownloadResult value) => throw new IOException("log file is locked");
    }

    [Fact]
    public async Task DownloadAll_ListCannotBeFetched_FailsAsAWhole()
    {
        var service = TestService.Create(
            new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var result = await service.DownloadAllAsync(
            WallpaperSource.Bing, 3, _directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Network, result.Error.Kind);
    }

    [Fact]
    public async Task DownloadAll_CancelledMidway_ReturnsCancelled()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var service = TestService.Create(new StubHttpMessageHandler(async (request, token) =>
        {
            if (request.RequestUri!.AbsolutePath == "/HPImageArchive.aspx")
                return FakeBing.Page(request);

            await cancellation.CancelAsync();
            cancellation.Token.ThrowIfCancellationRequested();
            return FakeBing.Bytes();
        }));

        var result = await service.DownloadAllAsync(
            WallpaperSource.Bing, 8, _directory.Path, cancellationToken: cancellation.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Cancelled, result.Error.Kind);
        Assert.Empty(_directory.Files);
    }
}

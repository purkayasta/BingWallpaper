using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Downloading;

public sealed class FileDownloaderTests
{
    [Fact]
    public async Task Copy_WriteFails_ThrowsTheFileErrorNotANetworkError()
    {
        using var content = new ByteArrayContent(FakeBing.ImageBytes);
        await using var destination = new FullDiskStream();

        var error = await Assert.ThrowsAsync<IOException>(
            () => FileDownloader.CopyAsync(content, destination, TestContext.Current.CancellationToken));

        Assert.Same(destination.Error, error);
    }
}

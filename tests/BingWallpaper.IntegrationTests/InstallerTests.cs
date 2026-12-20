using Microsoft.Extensions.DependencyInjection;

namespace BingWallpaper.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class InstallerTests
{
    [Fact]
    public async Task AddBingWallpaper_ResolvedService_DownloadsFromBing()
    {
        using var directory = new TempDirectory();
        await using var provider = new ServiceCollection().AddBingWallpaper().BuildServiceProvider(validateScopes: true);
        var service = provider.GetRequiredService<IBingWallpaperService>();

        var result = await service.DownloadAllAsync(
            WallpaperSource.Bing, 1, directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.True(Assert.Single(result.Value).IsSuccess);
    }

    [Fact]
    public async Task CreateService_Factory_DownloadsFromBing()
    {
        using var directory = new TempDirectory();

        var result = await BingWallpaperInstaller.CreateService().DownloadAllAsync(
            WallpaperSource.Bing, 1, directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.True(Assert.Single(result.Value).IsSuccess);
    }
}

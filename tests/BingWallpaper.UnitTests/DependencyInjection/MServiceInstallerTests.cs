using Microsoft.Extensions.DependencyInjection;

namespace BingWallpaper.UnitTests.DependencyInjection;

public sealed class MServiceInstallerTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AddBingWallpaper_AppHasClientsWithTheSameTypeNames_StillResolves(bool appRegistersFirst)
    {
        var services = new ServiceCollection();

        if (appRegistersFirst)
            AddAppClients(services);
        services.AddBingWallpaper();
        if (!appRegistersFirst)
            AddAppClients(services);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.NotNull(provider.GetRequiredService<IBingWallpaperService>());
    }

    [Fact]
    public void AddBingWallpaper_DownloadClient_HasNoTimeoutOfItsOwn()
    {
        using var provider = new ServiceCollection().AddBingWallpaper().BuildServiceProvider();

        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient("BingWallpaper.FileDownloader");

        Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
    }

    private static void AddAppClients(IServiceCollection services)
    {
        services.AddHttpClient<BingProvider>();
        services.AddHttpClient<SpotlightProvider>();
        services.AddHttpClient<FileDownloader>();
    }

    private sealed class BingProvider(HttpClient client)
    {
        public HttpClient Client => client;
    }

    private sealed class SpotlightProvider(HttpClient client)
    {
        public HttpClient Client => client;
    }

    private sealed class FileDownloader(HttpClient client)
    {
        public HttpClient Client => client;
    }
}

using Microsoft.Extensions.DependencyInjection;

namespace BingWallpaper;

/// <summary>Registration for Microsoft dependency injection.</summary>
public static class MServiceInstaller
{
    /// <summary>Registers <see cref="IBingWallpaperService"/>.</summary>
    public static IServiceCollection AddBingWallpaper(this IServiceCollection services)
    {
        services.AddHttpClient<BingProvider>("BingWallpaper.BingProvider").ConfigurePrimaryHttpMessageHandler(HttpDefaults.CreateHandler);
        services.AddHttpClient<SpotlightProvider>("BingWallpaper.SpotlightProvider").ConfigurePrimaryHttpMessageHandler(HttpDefaults.CreateHandler);
        services.AddHttpClient<FileDownloader>("BingWallpaper.FileDownloader")
            .ConfigureHttpClient(client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(HttpDefaults.CreateHandler);

        services.AddTransient<IWallpaperProvider>(provider => provider.GetRequiredService<BingProvider>());
        services.AddTransient<IWallpaperProvider>(provider => provider.GetRequiredService<SpotlightProvider>());
        services.AddTransient<IBingWallpaperService, BingWallpaperService>();

        return services;
    }
}

using System.Net;

namespace BingWallpaper;

internal static class HttpDefaults
{
    // Bing sets several cookies on each response; the library needs none.
    public static SocketsHttpHandler CreateHandler() => new()
    {
        UseCookies = false,
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    };
}

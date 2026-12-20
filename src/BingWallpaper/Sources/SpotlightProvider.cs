using System.Text.Json;

namespace BingWallpaper;

internal sealed class SpotlightProvider(HttpClient httpClient) : IWallpaperProvider
{
    private const int PageSize = 4;

    // The selection is random, so repeats are possible and the number of calls needs a limit.
    private const int MaxCalls = 8;

    private const string Endpoint = "https://fd.api.iris.microsoft.com/v4/api/selection?placement=88000820";

    private const string LinkPrefix = "microsoft-edge:";

    // Some markets get the product name, translated or not, instead of a title.
    private static readonly string[] PlaceholderTitles =
        ["Windows Spotlight", "Windows স্পটলাইট", "تسليط الضوء من النوافذ"];

    public WallpaperSource Source => WallpaperSource.Spotlight;

    public int MaxCount => 16;

    public async Task<IReadOnlyList<Wallpaper>> GetAsync(
        int count, WallpaperMarket market, CancellationToken cancellationToken)
    {
        var url = new Uri(
            $"{Endpoint}&bcnt={PageSize}&country={market.GetCountryCode()}&locale={market.GetCode()}&fmt=json");
        var wallpapers = new List<Wallpaper>(count);
        var seen = new HashSet<string>();
        JsonException? unreadable = null;

        try
        {
            for (var call = 0; call < MaxCalls && wallpapers.Count < count; call++)
            {
                var response = await httpClient
                    .ReadJsonAsync(url, SpotlightJsonContext.Default.SpotlightResponse, cancellationToken)
                    .ConfigureAwait(false);
                var batch = response?.Batch;

                // Errors arrive with a success status and no items. Keep what earlier calls returned.
                if (batch?.Items is not { Count: > 0 } && batch?.Errors is { Count: > 0 } errors)
                {
                    if (wallpapers.Count > 0)
                        break;

                    throw new InvalidDataException($"Spotlight returned an error: {errors[0].Message}");
                }

                foreach (var entry in batch?.Items ?? [])
                {
                    try
                    {
                        if (Map(entry, market) is { } wallpaper && wallpapers.Count < count && seen.Add(wallpaper.Id))
                            wallpapers.Add(wallpaper);
                    }
                    catch (JsonException error)
                    {
                        unreadable = error;
                    }
                }
            }
        }
        catch (Exception error) when (wallpapers.Count > 0 && !cancellationToken.IsCancellationRequested
            && error is HttpRequestException or JsonException or OperationCanceledException)
        {
        }

        if (wallpapers.Count == 0 && unreadable is not null)
            throw new InvalidDataException("Spotlight returned only unreadable entries.", unreadable);

        return wallpapers;
    }

    private static Wallpaper? Map(SpotlightEntry entry, WallpaperMarket market)
    {
        if (string.IsNullOrWhiteSpace(entry.Item))
            return null;

        var ad = JsonSerializer.Deserialize(entry.Item, SpotlightJsonContext.Default.SpotlightItem)?.Ad;
        if (ad is null)
            return null;

        var images = new List<WallpaperImage>(2);
        Add(ad.Landscape, ImageResolution.UltraHd, ImageOrientation.Landscape, 3840, 2160);
        Add(ad.Portrait, ImageResolution.FullHd, ImageOrientation.Portrait, 1080, 1920);

        if (images.Count == 0)
            return null;

        return new Wallpaper
        {
            Id = string.IsNullOrWhiteSpace(ad.EntityId)
                ? Path.GetFileNameWithoutExtension(images[0].Url.AbsolutePath)
                : ad.EntityId,
            Source = WallpaperSource.Spotlight,
            Market = market,
            Title = Title(ad),
            Description = NullIfBlank(ad.Description),
            Copyright = NullIfBlank(ad.Copyright),
            InfoLink = Link(ad.Link),
            Images = images,
        };

        void Add(SpotlightImage? image, ImageResolution resolution, ImageOrientation orientation, int width, int height)
        {
            if (WebUri(image?.Asset) is { } url)
                images.Add(new(resolution, orientation, width, height, url));
        }
    }

    // The first line of the hover text names the place or subject.
    private static string Title(SpotlightAd ad)
    {
        var title = ad.Title?.Trim();
        if (!string.IsNullOrEmpty(title) && !PlaceholderTitles.Contains(title))
            return title;

        var caption = ad.HoverText?.Split('\n')[0].Trim();
        return caption is null || caption.StartsWith('©') ? string.Empty : caption;
    }

    // The link is written for Windows, which opens it in Edge.
    private static Uri? Link(string? link)
        => WebUri(link?.StartsWith(LinkPrefix, StringComparison.OrdinalIgnoreCase) == true
            ? link[LinkPrefix.Length..]
            : link);

    private static Uri? WebUri(string? text)
        => Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri : null;

    private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;
}

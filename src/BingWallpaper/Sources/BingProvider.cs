using System.Globalization;

namespace BingWallpaper;

internal sealed class BingProvider(HttpClient httpClient) : IWallpaperProvider
{
    private const int PageSize = 8;

    // Bing treats any higher index as 7, so the second page overlaps the first by one image.
    private const int LastIndex = 7;

    private static readonly Uri BaseUri = new("https://www.bing.com");

    public WallpaperSource Source => WallpaperSource.Bing;

    public int MaxCount => LastIndex + PageSize;

    public async Task<IReadOnlyList<Wallpaper>> GetAsync(
        int count, WallpaperMarket market, CancellationToken cancellationToken)
    {
        var code = market.GetCode();
        var pages = new List<Task<BingResponse?>> { GetPageAsync(0, Math.Min(count, PageSize), code, cancellationToken) };

        if (count > PageSize)
            pages.Add(GetPageAsync(LastIndex, count - LastIndex, code, cancellationToken));

        var responses = await Task.WhenAll(pages).ConfigureAwait(false);

        return responses
            .SelectMany(response => response?.Images ?? [])
            .Where(image => !string.IsNullOrWhiteSpace(image.Url))
            .Select(image => Map(image, market))
            .DistinctBy(wallpaper => wallpaper.Id)
            .Take(count)
            .ToList();
    }

    private Task<BingResponse?> GetPageAsync(int index, int count, string code, CancellationToken cancellationToken)
    {
        var url = new Uri(BaseUri, $"/HPImageArchive.aspx?format=js&idx={index}&n={count}&mkt={code}");
        return httpClient.ReadJsonAsync(url, BingJsonContext.Default.BingResponse, cancellationToken);
    }

    private static Wallpaper Map(BingImage image, WallpaperMarket market)
    {
        var (description, copyright) = SplitCopyright(image.Copyright);

        // The rest-of-world feed titles every image "Info".
        var title = string.IsNullOrWhiteSpace(image.Title) || image.Title == "Info"
            ? description ?? string.Empty
            : image.Title;

        return new Wallpaper
        {
            Id = image.Hash ?? image.Url!,
            Source = WallpaperSource.Bing,
            Market = market,
            Title = title,
            Description = description,
            Copyright = copyright,
            Date = DateOnly.TryParseExact(image.StartDate, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : null,
            InfoLink = Uri.TryCreate(image.CopyrightLink, UriKind.Absolute, out var link) && link.Scheme is "http" or "https"
                ? link
                : null,
            Images = BuildImages(image),
        };
    }

    private static List<WallpaperImage> BuildImages(BingImage image)
    {
        if (string.IsNullOrWhiteSpace(image.UrlBase))
            return [new(ImageResolution.FullHd, ImageOrientation.Landscape, 1920, 1080, new Uri(BaseUri, image.Url))];

        WallpaperImage Size(ImageResolution resolution, ImageOrientation orientation, int width, int height, string suffix)
            => new(resolution, orientation, width, height, new Uri(BaseUri, $"{image.UrlBase}_{suffix}.jpg"));

        return
        [
            Size(ImageResolution.Hd, ImageOrientation.Landscape, 1366, 768, "1366x768"),
            Size(ImageResolution.FullHd, ImageOrientation.Landscape, 1920, 1080, "1920x1080"),
            Size(ImageResolution.UltraHd, ImageOrientation.Landscape, 3840, 2160, "UHD"),
            Size(ImageResolution.FullHd, ImageOrientation.Portrait, 1080, 1920, "1080x1920"),
        ];
    }

    // "Two pandas, China (© Jane Doe)" becomes the caption and the credit.
    private static (string? Description, string? Copyright) SplitCopyright(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return (null, null);

        var mark = text.LastIndexOf('©');
        var open = mark < 0 ? -1 : text.LastIndexOfAny(['(', '（'], mark);

        return open <= 0
            ? (text, text)
            : (text[..open].Trim(), Unbracket(text[(open + 1)..]));
    }

    private static string Unbracket(string credit)
    {
        var trimmed = credit.TrimEnd();
        return trimmed.EndsWith(')') || trimmed.EndsWith('）') ? trimmed[..^1].TrimEnd() : trimmed;
    }
}

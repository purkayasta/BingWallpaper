using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace BingWallpaper.UnitTests.Support;

internal static class FakeBing
{
    private static readonly DateOnly Newest = new(2026, 12, 19);

    public static readonly byte[] ImageBytes = [0xFF, 0xD8, 0xFF, 0xD9];

    public static object Image(
        int day,
        string? title = null,
        string? copyright = null,
        string? startDate = null,
        string? link = "https://www.bing.com/search?q=x") => new
        {
            startdate = startDate ?? Newest.AddDays(-day).ToString("yyyyMMdd", CultureInfo.InvariantCulture),
            url = $"/th?id=image{day}_1920x1080.jpg",
            urlbase = $"/th?id=image{day}",
            copyright = copyright ?? $"Caption {day} (© Author {day})",
            copyrightlink = link,
            title = title ?? $"Title {day}",
            hsh = $"hash{day}",
        };

    public static HttpResponseMessage Json(params object[] images)
        => Raw(JsonSerializer.Serialize(new { images }));

    public static HttpResponseMessage Raw(string body)
        => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Bytes()
        => new(HttpStatusCode.OK) { Content = new ByteArrayContent(ImageBytes) };

    public static HttpResponseMessage Page(HttpRequestMessage request)
    {
        var query = request.RequestUri!.Query.TrimStart('?')
            .Split('&')
            .Select(pair => pair.Split('='))
            .ToDictionary(pair => pair[0], pair => pair[1]);
        var first = Math.Min(int.Parse(query["idx"], CultureInfo.InvariantCulture), 7);
        var count = Math.Min(int.Parse(query["n"], CultureInfo.InvariantCulture), 8);

        return Json([.. Enumerable.Range(first, count).Select(day => Image(day))]);
    }

    public static HttpResponseMessage PagesAndImages(HttpRequestMessage request)
        => request.RequestUri!.AbsolutePath == "/HPImageArchive.aspx" ? Page(request) : Bytes();
}

using System.Text.Json;

namespace BingWallpaper.UnitTests.Support;

internal static class FakeSpotlight
{
    public static object Ad(
        int id,
        string? title = null,
        string? entityId = null,
        string? hoverText = null,
        string? description = null,
        string? copyright = null,
        string? link = null,
        string? landscape = null,
        string? portrait = null) => new
        {
            entityId = entityId ?? $"entity{id}",
            title = title ?? $"Title {id}",
            iconHoverText = hoverText ?? $"Caption {id}\r\n© Author {id}\r\nRight-click to learn more",
            description = description ?? $"Description {id}",
            copyright = copyright ?? $"© Author {id}",
            ctaUri = link ?? $"microsoft-edge:https://www.bing.com/spotlight?spotlightid={id}",
            landscapeImage = new { asset = landscape ?? $"https://images.test/{id}_3840x2160.jpg" },
            portraitImage = new { asset = portrait ?? $"https://images.test/{id}_1080x1920.jpg" },
        };

    public static HttpResponseMessage Batch(params object[] ads)
        => Items([.. ads.Select(ad => JsonSerializer.Serialize(new { ad }))]);

    public static HttpResponseMessage Items(params string[] items)
        => FakeBing.Raw(JsonSerializer.Serialize(
            new { batchrsp = new { ver = "1.0", items = items.Select(item => new { item }) } }));

    public static HttpResponseMessage Error(string message)
        => FakeBing.Raw(JsonSerializer.Serialize(
            new { batchrsp = new { ver = "1.0", errors = new[] { new { code = 2040, msg = message } } } }));

    public static Func<HttpRequestMessage, HttpResponseMessage> Sequence(params Func<HttpResponseMessage>[] responses)
    {
        var call = -1;
        return _ => responses[Math.Min(Interlocked.Increment(ref call), responses.Length - 1)]();
    }

    public static HttpResponseMessage Page(int first) => Batch([.. Enumerable.Range(first, 4).Select(id => Ad(id))]);
}

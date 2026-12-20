using System.Text.Json.Serialization;

namespace BingWallpaper;

// Only the fields the library uses. Bing sends the dates as strings.
internal sealed record BingResponse(
    [property: JsonPropertyName("images")] IReadOnlyList<BingImage>? Images);

internal sealed record BingImage(
    [property: JsonPropertyName("startdate")] string? StartDate,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("urlbase")] string? UrlBase,
    [property: JsonPropertyName("copyright")] string? Copyright,
    [property: JsonPropertyName("copyrightlink")] string? CopyrightLink,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("hsh")] string? Hash);

[JsonSerializable(typeof(BingResponse))]
internal sealed partial class BingJsonContext : JsonSerializerContext;

using System.Text.Json.Serialization;

namespace BingWallpaper;

// Only the fields the library uses. Each item is itself JSON, held in a string.
internal sealed record SpotlightResponse(
    [property: JsonPropertyName("batchrsp")] SpotlightBatch? Batch);

internal sealed record SpotlightBatch(
    [property: JsonPropertyName("items")] IReadOnlyList<SpotlightEntry>? Items,
    [property: JsonPropertyName("errors")] IReadOnlyList<SpotlightError>? Errors);

internal sealed record SpotlightEntry(
    [property: JsonPropertyName("item")] string? Item);

internal sealed record SpotlightError(
    [property: JsonPropertyName("msg")] string? Message);

internal sealed record SpotlightItem(
    [property: JsonPropertyName("ad")] SpotlightAd? Ad);

internal sealed record SpotlightAd(
    [property: JsonPropertyName("entityId")] string? EntityId,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("iconHoverText")] string? HoverText,
    [property: JsonPropertyName("copyright")] string? Copyright,
    [property: JsonPropertyName("ctaUri")] string? Link,
    [property: JsonPropertyName("landscapeImage")] SpotlightImage? Landscape,
    [property: JsonPropertyName("portraitImage")] SpotlightImage? Portrait);

internal sealed record SpotlightImage(
    [property: JsonPropertyName("asset")] string? Asset);

[JsonSerializable(typeof(SpotlightResponse))]
[JsonSerializable(typeof(SpotlightItem))]
internal sealed partial class SpotlightJsonContext : JsonSerializerContext;

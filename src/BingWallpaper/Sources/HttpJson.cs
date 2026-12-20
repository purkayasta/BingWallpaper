using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;

namespace BingWallpaper;

internal static class HttpJson
{
    public static async Task<T?> ReadJsonAsync<T>(
        this HttpClient client, Uri url, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        try
        {
            return await client.GetFromJsonAsync(url, type, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException error)
        {
            throw new HttpRequestException("The connection failed while reading the response.", error);
        }
    }
}

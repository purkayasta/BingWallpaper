namespace BingWallpaper;

internal sealed class FileDownloader(HttpClient httpClient)
{
    public async Task<string> DownloadAsync(Uri url, string path, TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (File.Exists(path))
            return path;

        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);

        // Written under a temporary name so a failed download never leaves a partial image.
        var temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");

        // HttpClient.Timeout stops at the response headers, so this limit also covers the body.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);

        try
        {
            using var response = await httpClient
                .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, limit.Token)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using (var file = File.Create(temporary))
                await response.Content.CopyToAsync(file, limit.Token).ConfigureAwait(false);

            try
            {
                File.Move(temporary, path);
            }
            catch (IOException) when (File.Exists(path))
            {
                // Another download saved the same image first.
            }

            return path;
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            // Either our limit or HttpClient's own timeout; the caller did not cancel.
            throw new TimeoutException($"Downloading {url} took too long.", error);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}

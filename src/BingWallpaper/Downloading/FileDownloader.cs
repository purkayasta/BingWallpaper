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

        // The client has no timeout of its own, so this is the only limit, from request to saved file.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);

        try
        {
            using var response = await httpClient
                .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, limit.Token)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using (var file = File.Create(temporary))
                await CopyAsync(response.Content, file, limit.Token).ConfigureAwait(false);

            var unframed = response.Version.Major == 1 && response.Content.Headers.ContentLength is null
                && response.Headers.TransferEncodingChunked != true;
            if (!IsJpeg(temporary, checkEnd: unframed))
                throw new InvalidDataException($"{url} did not return a complete JPEG image.");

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
            // The time limit ran out; the caller did not cancel.
            throw new TimeoutException($"Downloading {url} took too long.", error);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static bool IsJpeg(string path, bool checkEnd)
    {
        using var file = File.OpenRead(path);
        if (file.ReadByte() != 0xFF || file.ReadByte() != 0xD8)
            return false;
        if (!checkEnd)
            return true;

        file.Seek(-2, SeekOrigin.End);
        return file.ReadByte() == 0xFF && file.ReadByte() == 0xD9;
    }

    internal static async Task CopyAsync(HttpContent content, Stream destination, CancellationToken cancellationToken)
    {
        await using var source = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var buffer = new byte[81920];
        int read;

        while ((read = await ReadAsync(source, buffer, cancellationToken).ConfigureAwait(false)) > 0)
            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
    }

    private static async Task<int> ReadAsync(Stream source, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException error)
        {
            throw new HttpRequestException("The connection failed while reading the image.", error);
        }
    }
}

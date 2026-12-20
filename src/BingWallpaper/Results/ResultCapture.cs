using System.Net;
using System.Text.Json;

namespace BingWallpaper;

// The one place where exceptions become results.
internal static class ResultCapture
{
    public static async Task<Result<T>> CaptureAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return Result<T>.Success(await action().ConfigureAwait(false));
        }
        catch (Exception exception)
        {
            return Result<T>.Failure(From(exception, cancellationToken));
        }
    }

    public static Result<T> Invalid<T>(string message) where T : class
        => Result<T>.Failure(new WallpaperError(ErrorKind.InvalidArgument, message));

    private static WallpaperError From(Exception exception, CancellationToken cancellationToken)
    {
        var kind = exception switch
        {
            OperationCanceledException when cancellationToken.IsCancellationRequested => ErrorKind.Cancelled,
            OperationCanceledException or TimeoutException => ErrorKind.Timeout,
            HttpRequestException { StatusCode: HttpStatusCode.NotFound } => ErrorKind.NotFound,
            HttpRequestException or HttpIOException => ErrorKind.Network,
            JsonException or NotSupportedException or InvalidDataException => ErrorKind.InvalidResponse,
            IOException or UnauthorizedAccessException => ErrorKind.FileSystem,
            ArgumentException => ErrorKind.InvalidArgument,
            _ => ErrorKind.Unexpected,
        };

        return new WallpaperError(kind, exception.Message, exception);
    }
}

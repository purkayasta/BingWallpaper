namespace BingWallpaper.UnitTests;

/// <summary>Answers requests from a function, so tests need no network. Records what was asked for.</summary>
internal sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<Uri> _requests = new();

    public IReadOnlyCollection<Uri> Requests => _requests;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Enqueue(request.RequestUri!);
        return Task.FromResult(respond(request));
    }
}

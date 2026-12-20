namespace BingWallpaper.UnitTests.Support;

internal sealed class FullDiskStream : MemoryStream
{
    public IOException Error { get; } = new("No space left on device.");

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        => ValueTask.FromException(Error);
}

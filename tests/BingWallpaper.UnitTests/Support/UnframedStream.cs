namespace BingWallpaper.UnitTests.Support;

internal sealed class UnframedStream(byte[] bytes) : MemoryStream(bytes)
{
    public override bool CanSeek => false;
}

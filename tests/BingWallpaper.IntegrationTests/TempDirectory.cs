namespace BingWallpaper.IntegrationTests;

internal sealed class TempDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("bingwallpaper-integration-").FullName;

    public void Dispose() => Directory.Delete(Path, recursive: true);
}

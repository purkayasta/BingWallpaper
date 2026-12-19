using System.Text;
using BingWallpaper;

Console.OutputEncoding = Encoding.UTF8;

// Usage: [directory] [Bing|Spotlight]
var service = BingWallpaperInstaller.CreateService();
var directory = Path.GetFullPath(args.Length > 0 ? args[0] : "wallpapers");

var source = WallpaperSource.Bing;

if (args.Length > 1 && !Enum.TryParse(args[1], ignoreCase: true, out source))
{
    Console.WriteLine($"⚡ Unknown source: {args[1]}");
    return 1;
}

Console.WriteLine($"Downloading {source.ToStr()} wallpapers 🌟");

var batch = await service.DownloadAllAsync(source, 15, directory, WallpaperMarket.UnitedStates);

if (!batch.IsSuccess)
{
    Console.WriteLine($"⚡ {batch.Error.Kind.ToStr()}: {batch.Error.Message}");
    return 1;
}

foreach (var result in batch.Value)
{
    Console.WriteLine($"{result.Wallpaper.Date:yyyy-MM-dd} {result.Wallpaper.Title}");
    Console.WriteLine(result.IsSuccess ? $"  ✅ {result.FilePath}" : $"  ⚡ {result.Error.Message}");
}

return 0;

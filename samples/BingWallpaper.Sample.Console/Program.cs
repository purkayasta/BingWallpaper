using System.Text;
using BingWallpaper;

Console.OutputEncoding = Encoding.UTF8;

var service = BingWallpaperInstaller.CreateService();
var directory = Path.GetFullPath(args.Length > 0 ? args[0] : "wallpapers");

Console.WriteLine("Downloading wallpapers 🌟");

var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, directory, WallpaperMarket.UnitedStates);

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

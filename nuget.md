# BingWallpaper

Download Bing's picture of the day and Windows Spotlight wallpapers. Needs .NET 10 or later.

## Install

```bash
dotnet add package BingWallpaper
```

## Use

```c#
using BingWallpaper;

// Without a container
IBingWallpaperService service = BingWallpaperInstaller.CreateService();

// Or with Microsoft dependency injection, then inject IBingWallpaperService
services.AddBingWallpaper();
```

Download the last 15 Bing wallpapers into a folder:

```c#
var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers");

if (batch.IsSuccess)
    foreach (var item in batch.Value)
        Console.WriteLine(item.IsSuccess ? item.FilePath : item.Error.Message);
```

Get the details without downloading:

```c#
var result = await service.GetWallpapersAsync(WallpaperSource.Bing, 15, WallpaperMarket.Japan);

if (result.IsSuccess)
    foreach (var wallpaper in result.Value)
        Console.WriteLine(wallpaper.Title);
```

Download one, choosing the size:

```c#
var download = await service.DownloadAsync(
    result.Value[0],
    "wallpapers",
    new DownloadOptions { Resolution = ImageResolution.UltraHd, Orientation = ImageOrientation.Landscape });
```

Use `WallpaperSource.Spotlight` for Windows Spotlight.

No call throws: check `IsSuccess`, then read `Value` or `Error`.

More examples are on [GitHub](https://github.com/purkayasta/BingWallpaper).

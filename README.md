# Bing Wallpaper API

## Give it a star if you like the project. 👏 🌠 🌟

BingWallpaper API is for you to download Bing daily and Windows Spotlight wallpapers at ease.

![Nuget](https://img.shields.io/nuget/v/BingWallpaper)
![Nuget](https://img.shields.io/nuget/dt/BingWallpaper?style=plastic)
![Nuget](https://img.shields.io/github/repo-size/purkayasta/BingWallpaper?style=social)
![Nuget](https://img.shields.io/github/last-commit/purkayasta/BingWallpaper?style=flat-square)

Give it a go from [Nuget](https://www.nuget.org/packages/BingWallpaper/)

## Usage

```c#
using BingWallpaper;

// Without a container
IBingWallpaperService service = BingWallpaperInstaller.CreateService();

// Or with Microsoft dependency injection
services.AddBingWallpaper();
```

Nothing throws: every call returns a result holding either the value or the error.

Get the details:

```c#
var result = await service.GetWallpapersAsync(WallpaperSource.Bing, 15, WallpaperMarket.Japan);

if (!result.IsSuccess)
{
    Console.WriteLine($"{result.Error.Kind.ToStr()}: {result.Error.Message}");
    return;
}

var wallpapers = result.Value;
```

Download them all, four at a time by default:

```c#
var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers");

if (batch.IsSuccess)
    foreach (var item in batch.Value)
        Console.WriteLine(item.IsSuccess ? item.FilePath : item.Error.Message);
```

Download one, choosing the size:

```c#
var download = await service.DownloadAsync(
    wallpapers[0],
    "wallpapers",
    new DownloadOptions { Resolution = ImageResolution.UltraHd, Orientation = ImageOrientation.Portrait });
```

Windows Spotlight works the same way:

```c#
var batch = await service.DownloadAllAsync(WallpaperSource.Spotlight, 8, "wallpapers");
```

Spotlight differs from Bing:

- Up to 16 images, chosen at random on each call, so you may get fewer than you ask for.
- No date.
- One size per orientation, 3840x2160 landscape and 1080x1920 portrait, so `Resolution` has no effect.
- Some markets, such as Russia, have no images and return an error.

Show the markets in a list:

```c#
foreach (var market in WallpaperMarket.ToList())
    Console.WriteLine($"{market.Name} ({market.Value.GetCode()})");
```

The pictures are copyrighted by their owners and are meant for wallpaper use only.

A file that is already there is kept and its path returned. A response that is not a JPEG image is not saved and fails with `ErrorKind.InvalidResponse`.

Pass `progress` to `DownloadAllAsync` to hear about each image as it finishes. An exception thrown by it is ignored, so handle errors inside it.

Each image has 60 seconds to download. Change it with `ImageTimeout`; a slow image fails with `ErrorKind.Timeout` and the rest of the batch carries on:

```c#
var options = new DownloadOptions { ImageTimeout = TimeSpan.FromSeconds(20) };
var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers", options: options);
```

## Upgrading from 1.x

2.0 is a breaking release and needs .NET 10 or later.

| 1.x | 2.0 |
|---|---|
| `using BingWallpaper.Contracts;`, `.Installer;`, `.Models;` | `using BingWallpaper;` |
| `GetDailyWallpaperInfo`, `GetDailyWallpaperInfoAsync` | `GetWallpapersAsync` |
| `Download`, `DownloadAsync` returning `bool` | `DownloadAsync` returning `Result<string>` with the file path |
| File name, extension and folder prefix arguments | The library names the file |
| Locale string such as `"ja-JP"` | `WallpaperMarket.Japan` |
| `BingImageInfo` | `Wallpaper` |

Made ❤ with C#.
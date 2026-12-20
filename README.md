<div align="center">

<img src="assets/bing-wallpaper-icon.png" alt="BingWallpaper icon" width="112" />

# BingWallpaper

**Bing's picture of the day and Windows Spotlight, in two lines of C#.**

[![NuGet](https://img.shields.io/nuget/v/BingWallpaper?style=for-the-badge&logo=nuget&logoColor=white&label=NuGet&color=004880)](https://www.nuget.org/packages/BingWallpaper/)
[![Downloads](https://img.shields.io/nuget/dt/BingWallpaper?style=for-the-badge&logo=nuget&logoColor=white&label=Downloads&color=0078D4)](https://www.nuget.org/packages/BingWallpaper/)
[![.NET](https://img.shields.io/badge/.NET-10%20%7C%2011-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
![Native AOT](https://img.shields.io/badge/Native%20AOT-ready-2EA043?style=for-the-badge)
[![License](https://img.shields.io/github/license/purkayasta/BingWallpaper?style=for-the-badge&color=F2C811)](LICENSE.txt)

<kbd>[Quick start](#-quick-start)</kbd> · <kbd>[Recipes](#-recipes)</kbd> · <kbd>[Bing or Spotlight](#-bing-or-spotlight)</kbd> · <kbd>[Markets](#-markets)</kbd> · <kbd>[Errors](#-when-things-go-wrong)</kbd> · <kbd>[Upgrading](#-upgrading-from-1x)</kbd>

</div>

<br />

```c#
var service = BingWallpaperInstaller.CreateService();
await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers");
```

That's the last 15 days of Bing wallpapers, saved as JPEGs in `wallpapers/`.

<table>
<tr>
<td width="33%" valign="top">

### 🌄 Two sources
Bing's daily image, up to 15 days back, and Windows Spotlight's random picks, up to 16 at a time.

</td>
<td width="33%" valign="top">

### 🧯 Nothing throws
Every call returns a `Result`. A dropped connection, a timeout or a full disk is a value you can check, never an exception you have to catch.

</td>
<td width="33%" valign="top">

### 🗂️ Files sorted out
The library names each file, saves only real JPEGs, never leaves half a file behind and keeps any file that's already there.

</td>
</tr>
</table>

---

## 🚀 Quick start

```bash
dotnet add package BingWallpaper
```

Create the service directly, or register it with Microsoft dependency injection:

```c#
using BingWallpaper;

// Without a container
IBingWallpaperService service = BingWallpaperInstaller.CreateService();

// With dependency injection, then inject IBingWallpaperService
services.AddBingWallpaper();
```

> [!NOTE]
> 2.0 needs .NET 10 or later. Coming from 1.x? See [Upgrading](#-upgrading-from-1x).

---

## 🍳 Recipes

### Get the details

```c#
var result = await service.GetWallpapersAsync(WallpaperSource.Bing, 15, WallpaperMarket.Japan);

if (!result.IsSuccess)
{
    Console.WriteLine($"{result.Error.Kind.ToStr()}: {result.Error.Message}");
    return;
}

var wallpapers = result.Value;
```

Each `Wallpaper` has a title, description, copyright, date, info link and every size available, newest first.

### Download them all

Downloads run four at a time by default. One failed image doesn't stop the rest: each comes back with its own result.

```c#
var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers");

if (batch.IsSuccess)
    foreach (var item in batch.Value)
        Console.WriteLine(item.IsSuccess ? item.FilePath : item.Error.Message);
```

### Download one, in the size you want

```c#
var download = await service.DownloadAsync(
    wallpapers[0],
    "wallpapers",
    new DownloadOptions { Resolution = ImageResolution.UltraHd, Orientation = ImageOrientation.Portrait });
```

If that exact size doesn't exist, you get the nearest one in the orientation you asked for.

### Windows Spotlight

Same calls, different source:

```c#
var batch = await service.DownloadAllAsync(WallpaperSource.Spotlight, 8, "wallpapers");
```

### Track progress

Pass `progress` to `DownloadAllAsync` to hear about each image as it finishes.

```c#
var progress = new Progress<DownloadResult>(item => Console.WriteLine($"Done: {item.Wallpaper.Title}"));
var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers", progress: progress);
```

> [!TIP]
> An exception thrown inside `progress` is ignored, so it can't break the batch. Handle your own errors in there.

### Tune the downloads

<details>
<summary><b>All <code>DownloadOptions</code></b></summary>
<br />

| Option | Default | What it does |
|---|---|---|
| `Resolution` | `FullHd` | Preferred size: `Hd` (1366x768), `FullHd` (1920x1080) or `UltraHd` (3840x2160). The nearest available size is used. |
| `Orientation` | `Landscape` | `Landscape` or `Portrait`. This one is required, not just preferred. |
| `MaxParallelDownloads` | `4` | How many images `DownloadAllAsync` downloads at once. |
| `ImageTimeout` | 60 seconds | The longest one image may take, from request to saved file. Use `Timeout.InfiniteTimeSpan` for no limit. |

</details>

A slow image fails with `ErrorKind.Timeout` while the rest of the batch carries on:

```c#
var options = new DownloadOptions { ImageTimeout = TimeSpan.FromSeconds(20) };
var batch = await service.DownloadAllAsync(WallpaperSource.Bing, 15, "wallpapers", options: options);
```

---

## ⚖️ Bing or Spotlight

| | 🔎 Bing | 🪟 Spotlight |
|---|---|---|
| **What you get** | The picture of the day, newest first | A random selection on every call |
| **Most per call** | 15 | 16, and sometimes fewer |
| **Date** | ✅ | ❌ |
| **Landscape sizes** | 1366x768, 1920x1080, 3840x2160 | 3840x2160 |
| **Portrait sizes** | 1080x1920 | 1080x1920 |
| **`Resolution` option** | Picks the size | No effect, there's one size per orientation |
| **Markets** | All 16 | All but Russia, which returns an error |

---

## 🌍 Markets

Pick the country and language of the results with `WallpaperMarket`. The default is `UnitedStates`.

| | | | |
|---|---|---|---|
| 🇺🇸 `UnitedStates` <sub>en-US</sub> | 🇬🇧 `UnitedKingdom` <sub>en-GB</sub> | 🇮🇳 `India` <sub>en-IN</sub> | 🇨🇦 `Canada` <sub>en-CA</sub> |
| 🇦🇺 `Australia` <sub>en-AU</sub> | 🇯🇵 `Japan` <sub>ja-JP</sub> | 🇨🇳 `China` <sub>zh-CN</sub> | 🇰🇷 `Korea` <sub>ko-KR</sub> |
| 🇩🇪 `Germany` <sub>de-DE</sub> | 🇫🇷 `France` <sub>fr-FR</sub> | 🇪🇸 `Spain` <sub>es-ES</sub> | 🇮🇹 `Italy` <sub>it-IT</sub> |
| 🇧🇷 `Brazil` <sub>pt-BR</sub> | 🇷🇺 `Russia` <sub>ru-RU</sub> | 🇧🇩 `Bangladesh` <sub>bn-BD</sub> | 🇸🇦 `SaudiArabia` <sub>ar-SA</sub> |

To list them in code, for a settings screen for example:

```c#
foreach (var market in WallpaperMarket.ToList())
    Console.WriteLine($"{market.Name} ({market.Value.GetCode()})");
```

---

## 🧯 When things go wrong

No call throws. Check `IsSuccess`, then read either `Value` or `Error`. Cancelling is an error too.

```mermaid
flowchart LR
    A["Call the service"] --> B{"IsSuccess?"}
    B -- yes --> C["Value: wallpapers or file path"]
    B -- no --> D["Error.Kind and Error.Message"]
```

<details>
<summary><b>Every <code>ErrorKind</code></b></summary>
<br />

| Kind | Meaning |
|---|---|
| `InvalidArgument` | A value passed in isn't allowed, such as a count above the source's limit. |
| `ImageUnavailable` | The wallpaper has no image in the orientation you asked for. |
| `NotFound` | The server doesn't have the file. |
| `Network` | The server couldn't be reached, or the connection dropped. |
| `Timeout` | The time limit ran out. |
| `InvalidResponse` | The server sent something unreadable, or something that isn't a JPEG. |
| `FileSystem` | The file couldn't be written. |
| `Cancelled` | You cancelled. |
| `Unexpected` | Anything else. `Error.Exception` has the details for your logs. |

</details>

### 📁 How files are saved

Files are named `<date>_<market>_<title>_<width>x<height>.jpg`, for example `2026-12-20_en-US_Some-Title_1920x1080.jpg`. Spotlight images have no date, so they start with their ID instead.

- If the file is already there, it's kept and its path returned. Running a batch twice downloads only what's new.
- Each image is written under a temporary name first, so a failed download never leaves a partial file.
- Anything that isn't a JPEG isn't saved, and fails with `ErrorKind.InvalidResponse`.

---

## ⬆️ Upgrading from 1.x

2.0 is a breaking release and needs .NET 10 or later.

| 1.x | 2.0 |
|---|---|
| `using BingWallpaper.Contracts;`, `.Installer;`, `.Models;` | `using BingWallpaper;` |
| `GetDailyWallpaperInfo`, `GetDailyWallpaperInfoAsync` | `GetWallpapersAsync` |
| `Download`, `DownloadAsync` returning `bool` | `DownloadAsync` returning `Result<string>` with the file path |
| File name, extension and folder prefix arguments | The library names the file |
| Locale string such as `"ja-JP"` | `WallpaperMarket.Japan` |
| `BingImageInfo` | `Wallpaper` |

---

## 🧪 Try the samples

```bash
dotnet run --project samples/BingWallpaper.Sample.Console              # downloads to ./wallpapers
dotnet run --project samples/BingWallpaper.Sample.Console -- out Spotlight
dotnet run --project samples/BingWallpaper.Sample.WebApi               # Swagger UI at /swagger
```

---

> [!IMPORTANT]
> The pictures belong to their owners and are meant for wallpaper use only. This library uses Bing and Spotlight endpoints that aren't documented, so they can change without notice.

<div align="center">

<br />

If this saved you some time, a ⭐ helps others find it.

<sub>Made with ❤ and C# · <a href="LICENSE.txt">MIT License</a></sub>

</div>

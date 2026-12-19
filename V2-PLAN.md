# BingWallpaper 2.0 implementation plan

Status (2026-12-19): phases 1 and 2 are done on `features/v2`, and the test projects are set up without tests. Spotlight, the rest of phase 4 and the tests remain. Bug numbers and endpoint observations refer to [REVIEW.md](REVIEW.md).

## Goals

1. One interface for every wallpaper source, starting with Bing and Windows Spotlight.
2. Markets chosen by enum, with readable names for user interfaces.
3. Async only. The old `BingWallpaperService` and `IBingWallpaperService` are removed.
4. One root namespace, `BingWallpaper`, with folders used only to organise files.
5. All eight bugs from the review fixed or designed out.
6. Unit and integration tests, written after the implementation.

## Public API

```csharp
namespace BingWallpaper;

public interface IBingWallpaperService
{
    Task<Result<IReadOnlyList<Wallpaper>>> GetWallpapersAsync(
        WallpaperSource source, int count,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        CancellationToken cancellationToken = default);

    // Gives the path of the saved file.
    Task<Result<string>> DownloadAsync(
        Wallpaper wallpaper, string directory,
        DownloadOptions? options = null,
        CancellationToken cancellationToken = default);

    // Fetches the list and downloads all of it in parallel.
    Task<Result<IReadOnlyList<DownloadResult>>> DownloadAllAsync(
        WallpaperSource source, int count, string directory,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        DownloadOptions? options = null,
        IProgress<DownloadResult>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed record DownloadOptions
{
    public ImageResolution Resolution { get; init; } = ImageResolution.FullHd;
    public ImageOrientation Orientation { get; init; } = ImageOrientation.Landscape;
    public int MaxParallelDownloads { get; init; } = 4;
    public TimeSpan ImageTimeout { get; init; } = TimeSpan.FromSeconds(60);
}

public sealed record DownloadResult(Wallpaper Wallpaper, string? FilePath, WallpaperError? Error)
{
    public bool IsSuccess => Error is null;
}

// No method throws. Result<T> holds Value or Error.
public sealed record WallpaperError(ErrorKind Kind, string Message, Exception? Exception = null);

public enum WallpaperSource { Bing, Spotlight }
public enum ImageResolution { Hd, FullHd, UltraHd }
public enum ImageOrientation { Landscape, Portrait }
```

`Wallpaper` is one model for all sources: `Id`, `Source`, `Market`, `Title`, `Description`, `Copyright`, `Date` (`DateOnly?`, null for Spotlight), image URLs and `InfoLink`.

### Downloading everything

```csharp
var results = await service.DownloadAllAsync(
    WallpaperSource.Bing, 15, "Wallpapers", WallpaperMarket.Japan);
```

- Uses `Parallel.ForEachAsync`, limited by `MaxParallelDownloads` (at least 1).
- One failed image does not stop the others; its result carries the error.
- A failure to fetch the list, bad arguments and cancellation fail the whole result.
- Results keep the list's order. `progress` reports each image as it finishes, in any order.
- Repeated items are removed by `Id` first, so two tasks never write the same file. Each write uses its own temporary file.
- It works for both sources, since it sits above the providers.

### Enums and markets

All public enums use [`UtilityVerse.Enum`](https://www.nuget.org/packages/UtilityVerse.Enum/) 0.1.0, a source generator, so readable text needs no reflection.

```csharp
using UtilityVerse.Enum;

[EnumVerse]
public enum WallpaperMarket
{
    [EnumVerseName("United States (English)")] UnitedStates,
    [EnumVerseName("Japan (Japanese)")] Japan,
    [EnumVerseName("Bangladesh (Bangla)")] Bangladesh,
    // ...
}
```

What users get:

```csharp
WallpaperMarket.Japan.ToStr();             // "Japan (Japanese)"
"Japan (Japanese)".ToWallpaperMarket();    // WallpaperMarket.Japan
WallpaperMarket.ToList();                  // Value and Name pairs, for drop-down lists
```

| Enum | Readable text |
|---|---|
| `WallpaperMarket` | `Japan (Japanese)` |
| `WallpaperSource` | `Bing Daily`, `Windows Spotlight` |
| `ImageResolution` | `HD (1366x768)`, `Full HD (1920x1080)`, `Ultra HD (3840x2160)` |
| `ImageOrientation` | `Landscape`, `Portrait` |

The package holds one string per member, so the other market values stay as our own `switch` lookups:

```csharp
WallpaperMarket.Japan.GetCode();        // "ja-JP", sent to the APIs
WallpaperMarket.Japan.GetCountryCode(); // "JP", needed by Spotlight
WallpaperMarket.Japan.GetNativeName();  // "日本 (日本語)"
```

- `ToWallpaperMarket()` parses the readable text, not the code `ja-JP`.
- The generated `...EnumVerseExtensions` classes become part of our public API, and the package becomes a dependency of ours.
- `ToList()` called on the enum needs C# 14, the default for .NET 10 and later.
- The readable text does not change JSON output; the Web API sample writes member names.
- Start with the 16 tested markets: en-US, en-GB, en-IN, en-CA, en-AU, ja-JP, zh-CN, ko-KR, de-DE, fr-FR, es-ES, it-IT, pt-BR, ru-RU, bn-BD, ar-SA.
- Implement the lookups with `switch`, not reflection, so trimming and AOT work.
- Document that en-AU, ko-KR, ru-RU, bn-BD and ar-SA currently receive Bing's rest-of-world feed in English.
- A market outside the list needs a new enum value, so users wait for a release.

### Entry points and breaking changes

Both ways of getting the service stay, under their current names, and both return `IBingWallpaperService`:

```csharp
// Microsoft dependency injection
services.AddBingWallpaper();

// Factory, for apps without a container
IBingWallpaperService service = BingWallpaperInstaller.CreateService();
```

| Installer | Registers or builds | `HttpClient` |
|---|---|---|
| `MServiceInstaller` | The service, both providers and the downloader | Typed clients from `IHttpClientFactory` (bug 7) |
| `BingWallpaperInstaller` | The same parts, by hand | One shared static instance (bug 8) |

Both live in `DependencyInjection/`. A new provider has to be added to both.

| Removed or changed | Replacement |
|---|---|
| `IBingWallpaperService` | `IBingWallpaperService` |
| `GetDailyWallpaperInfo`, `GetDailyWallpaperInfoAsync` | `GetWallpapersAsync(WallpaperSource.Bing, ...)` |
| `Download`, `DownloadAsync` with URL, name and extension | `DownloadAsync(wallpaper, directory)`, which returns a `Result<string>` |
| String locale | `WallpaperMarket` |
| `BingImageInfo`, `BingWall` | `Wallpaper` |
| `BingWallpaper.Contracts`, `.Models`, `.Installer` | `BingWallpaper` |
| .NET 6 to 9 | Stay on 1.x or upgrade |

There is no compatibility layer and no obsolete member: 1.x code has to be updated, so the readmes need a migration guide.

## Internal design

```
src/BingWallpaper/          every file: namespace BingWallpaper;
  Abstractions/             IBingWallpaperService
  Models/                   Wallpaper, options, results, enums, market lookups
  Sources/                  IWallpaperProvider, BingProvider, SpotlightProvider, response types
  Services/                 WallpaperService
  Downloading/              file naming, safe writing
  Results/                  Result<T>, WallpaperError, ResultCapture
  DependencyInjection/      installers
```

`IWallpaperProvider` is internal: it names its source, states its maximum count and returns `Wallpaper` items. `WallpaperService` picks the provider. A new source needs one enum value, one provider and one registration.

The old service's work is split: fetching goes to `BingProvider` and file writing to `Downloading/`.

To keep testing possible later, providers and the downloader receive their `HttpClient` from outside.

Add an `.editorconfig` that disables `IDE0130` (namespace should match folder).

## Source rules

| Rule | Bing | Spotlight |
|---|---|---|
| Count | 1 to 15 | 1 to 16 (our limit) |
| Fetching | `idx=0`, then `idx=7`, fetched in parallel, repeats dropped | 4 per call, repeats dropped, at most 8 calls; may return fewer than asked |
| Sizes | `urlbase` + `_1366x768`, `_1920x1080`, `_UHD`; portrait `_1080x1920` | Fixed: 3840x2160 landscape, 1080x1920 portrait; the resolution option is ignored |
| Title fallback | If empty or `Info`, use the caption from `copyright` | If empty or `Windows Spotlight`, use `iconHoverText` (check for ko-KR) |

Only the portrait and `_UHD`, `_1920x1080`, `_1366x768` Bing suffixes have been tried, on one image. Fall back to the URL Bing returns if a size is missing.

## File naming and writing

- Bing: `2026-12-19_ja-JP_<title>_<width>x<height>.jpg`
- Spotlight: `<id>_<title>_<width>x<height>.jpg`
- Keep letters and digits from any language, and limit the name to 255 UTF-8 bytes.
- If the file already exists, return its path without downloading again.
- Write to a temporary file in the same folder, then rename.

## How the review's bugs are handled

| Bug | Handling |
|---|---|
| 1, 2 (files overwritten) | New file naming |
| 3 (duplicate image) | `BingProvider` paging |
| 4 (folder escape) | Designed out: no folder or extension arguments, and the library builds the file name |
| 5 (locale not escaped) | Designed out: the locale comes from the enum |
| 6 (partial file) | Temporary file, then rename |
| 7, 8 (`HttpClient` use) | New installers |

## Phases

Each implementation phase ends with a clean build and a run of both sample apps.

| Phase | Work | Check |
|---|---|---|
| 1. Core | New folders, root namespace, `.editorconfig`, models, enums with `UtilityVerse.Enum`, file naming and writing | Build passes |
| 2. Bing | `BingProvider`, `WallpaperService`, `DownloadAllAsync`, installers, source-generated JSON that reads numbers from strings, no cookies, error results; delete the old service, interface and models; move the samples over | 15 unique images and 15 files for each of the 16 markets |
| 3. Spotlight | Provider, parsing of the nested JSON and `batchrsp.errors`, absolute asset URLs | en-US, ja-JP and ko-KR download in both orientations |
| 4. Release | Samples (market picker in the Web API, enums as strings), XML docs, both readmes with a 1.x to 2.0 guide, `CLAUDE.md`, package description and tags | Pack, then install into new .NET 10 and 11 projects |
| 5. Tests (later) | Unit and integration test projects | Both suites pass |

2.0 should not be published before phase 5.

## Tests (later)

Not to be written during phases 1 to 4. Behaviours to cover will be confirmed before writing them.

Both use xUnit.

| Project | Uses | Covers |
|---|---|---|
| `tests/BingWallpaper.UnitTests` | Saved API responses and a fake HTTP handler | File naming, paging and repeat removal, title fallbacks, URL building per size and market, error responses, partial-file cleanup, one failure inside `DownloadAllAsync`, cancellation |
| `tests/BingWallpaper.IntegrationTests` | The live Bing and Spotlight endpoints | Response shape still parses, each market returns images, downloads produce valid JPEGs, installers resolve a working service |

Integration tests depend on undocumented endpoints and the network, so they are tagged to run separately from the unit tests.

## Decisions

| Question | Decision |
|---|---|
| Name of the interface | `IBingWallpaperService` |
| Package ID | Stays `BingWallpaper` |
| Test framework | xUnit |
| Folder layout | `src/`, `samples/`, `tests/` |

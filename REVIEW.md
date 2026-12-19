# BingWallpaper review

Date: 2026-12-19. Covers the working tree on `development`: package 2.0 (major release, breaking changes allowed), targeting `net10.0` and `net11.0`.

## Summary

The Bing API still works with the library. The serious problems are in the library itself:

- In 7 of 16 markets tested, downloading 15 wallpapers leaves **one file**, while every call reports success.
- A request for 15 wallpapers returns 14 unique images.

Fix these before publishing 2.0.

## Bing API

Checked against `https://www.bing.com/HPImageArchive.aspx`.

| Check | Result |
|---|---|
| Endpoint, parameters, 10 mapped fields | Working |
| Images per request | At most 8 |
| `idx` above 7 | Treated as 7 |
| History available | 15 days |
| Date fields | Sent as strings |
| Unknown locale (`xx-XX`, `garbage`) | Silently returns `en-US` |
| Fields the library does not map | `wp`, `drk`, `top`, `bot`, `hs`, and a top-level `tooltips` |
| Image format | JPEG |

`urlbase` plus a suffix gives other sizes: `_UHD.jpg` (3840x2160), `_1920x1080.jpg`, `_1366x768.jpg`, `_1080x1920.jpg` (portrait), `_800x600.jpg`, `_640x480.jpg`.

There is no earlier response to compare with, so it is unknown whether the unmapped fields are new. `wp` appears to say whether an image may be used as wallpaper. Bing's own `tooltips` text restricts downloaded images to wallpaper use.

## Results by market

15 images fetched and downloaded per market, using the title as the file name.

| Markets | Files left | Cause |
|---|---|---|
| en-US, en-GB, en-IN, en-CA, de-DE, fr-FR, es-ES, it-IT, pt-BR | 14 | Duplicate image (bug 3) |
| ja-JP, zh-CN | 1 (`.jpg`, hidden) | Non-Latin characters are stripped (bug 1) |
| en-AU, ko-KR, ru-RU, bn-BD, ar-SA | 1 (`Info.jpg`) | Every title is `Info` (bug 2) |

The `Info` markets receive Bing's rest-of-world feed (`ROW` in the image ID), with English descriptions. This was observed from one machine and may differ by caller location.

## Bugs

| # | Severity | Problem | Where | Fix |
|---|---|---|---|---|
| 1 | High | Non-Latin titles become an empty name, and files overwrite each other. German loses accented letters (`Glänzende` becomes `Glnzende`). | `Shared/Utils.cs`, `RemoveSpecialCharacters` | Keep letters from any language; use the date when the name is empty |
| 2 | High | Repeated titles overwrite each other without warning | `Implementation/BingWallpaperService.cs`, `Download`, `DownloadAsync` | Do not overwrite silently; show `startdate` in the file name in samples and readmes |
| 3 | High | Second page is requested at `idx=9`, which Bing treats as 7, so one image repeats | `Shared/Utils.cs`, `PrepareUrls` | Request `idx=7`, then drop the overlapping image |
| 4 | Medium | `folderPrefix = "../escaped"` writes outside the chosen folder | `Download`, `DownloadAsync` | Reject paths that leave the base folder, and check the extension |
| 5 | Medium | `locale` is not escaped, so `en-US&n=3` changes the request | `Shared/Utils.cs`, `GetProperBingUrl` | `Uri.EscapeDataString` |
| 6 | Medium | A connection drop mid-download would leave a partial file (found by reading the code, not reproduced) | `Download`, `DownloadAsync` | Write to a temporary file, then rename |
| 7 | Medium | A singleton holds one factory `HttpClient` for the life of the app, so connections and DNS are not refreshed by the factory | `Installer/MServiceInstaller.cs` | `services.AddHttpClient<...>()` |
| 8 | Low | Each `CreateService()` call creates a new connection pool | `Installer/BingWallpaperInstaller.cs` | Share one `HttpClient` |

## API improvements

- Add `CancellationToken` to the async methods.
- `ValidateWallpaperSource` and `ValidateDownload` throw plain `Exception`. Use `ArgumentOutOfRangeException` and `ArgumentException`. The sample Web API currently returns a server error for bad input.
- Replace `Console` output with `ILogger`, or return a result that includes the file path.
- Let callers choose the resolution, including UHD.
- Consider marking the sync methods obsolete, since they block on async calls.
- Turn on `GenerateDocumentationFile` so package users see the XML comments.
- In `README.md` and `nuget.md`, correct the factory name (`BingWallpaperInstaller.CreateService()`) and save images as `jpg`, not `png`.
- The package `Copyright` field says "All rights reserved", which conflicts in tone with the MIT license.

## Performance and memory

**Structs are not recommended.** Parsing one 8-image response:

| Model | Allocated | Time |
|---|---|---|
| Class (current) | 9,808 B | 14 µs |
| Struct | 10,576 B | 20 µs |

Structs allocated more, and changing the public model would break users. A 15-image fetch averaged 109 ms, so parsing is negligible next to the network. These are simple loop measurements, not a BenchmarkDotNet run.

Worth doing:

1. Fetch both pages in parallel. Expected saving is about one request, 40–90 ms in curl timings.
2. Disable cookies. Bing sets several on each response and the library does not need them.
3. Use source-generated JSON for trimming and AOT support, not for speed. It must allow numbers in strings.

No vulnerable packages were reported by `dotnet list package --vulnerable`.

## Proposed feature: Windows Spotlight images

Add Spotlight as a second image source. The endpoint is undocumented by Microsoft and known from community reverse engineering, so it can change without notice.

```
GET https://fd.api.iris.microsoft.com/v4/api/selection
    ?placement=88000820&bcnt=4&country=US&locale=en-US&fmt=json
```

### Observed behaviour

| Check | Result |
|---|---|
| Images per request | At most 4 (`bcnt=5` and `bcnt=8` return 4) |
| Required parameters | Sending `country` without `locale` returns a `BATCH_REDIRECT` error |
| Selection | Changes between calls; no date or index parameter was found or tested |
| Sizes | Landscape 3840x2160, portrait 1080x1920 |
| Localisation | Titles in the requested language for `en-US` and `ja-JP`; `ko-KR` titled all four `Windows Spotlight` |
| Useful fields | `title`, `description`, `iconHoverText`, `copyright`, `entityId`, `landscapeImage.asset`, `portraitImage.asset`, `ctaUri` |

### Design

- **Separate interface**, for example `ISpotlightService`. Spotlight has no dates and a different batch limit, so it does not fit `IBingWallpaperService`.
- **Registration** in both `BingWallpaperInstaller` and `MServiceInstaller`.
- **Parsing:** each entry in `batchrsp.items` holds a JSON string in `item`, so it has to be parsed a second time. The data is under `ad`.
- **Errors:** the response can report a failure in `batchrsp.errors` with no items.
- **Download:** asset URLs are absolute. The current `Download` adds `https://www.bing.com` in front, so it cannot be reused as it is. Images are served as `text/plain`, so do not rely on the content type.
- **File names:** use `entityId`, which avoids the naming problems in bugs 1 and 2. Whether it stays the same for an image across calls was not tested.
- **More than 4 images:** call repeatedly and drop repeats by `entityId` or asset URL, with a limit on the number of calls.
- **Readmes:** say that the photos are copyrighted and intended for wallpaper use.

## Plan for 2.0

See [V2-PLAN.md](V2-PLAN.md).

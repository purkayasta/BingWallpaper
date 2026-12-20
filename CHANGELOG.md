# Changelog

## 2.0

### New
- Windows Spotlight as a second wallpaper source.
- Download a whole list in parallel, with progress and a separate outcome for each image.
- Choose HD, Full HD or Ultra HD, in landscape or portrait.
- 16 markets to pick from, with readable and native names.
- Progress reporting, cancellation, and a time limit for each image.

### Fixed
- Wallpapers with non-Latin or repeated titles no longer overwrite each other.
- Asking Bing for 15 wallpapers no longer returns a duplicate.
- A failed download no longer leaves a partial file.
- An empty response or an error page is no longer saved as an image.

### Breaking changes
- Requires .NET 10 or later.
- Everything is in the `BingWallpaper` namespace.
- Calls return a result with the value or the error instead of throwing.
- `GetWallpapersAsync` replaces `GetDailyWallpaperInfo` and `GetDailyWallpaperInfoAsync`; the synchronous methods are gone.
- `DownloadAsync` takes a wallpaper and a folder, names the file itself and returns its path.
- `WallpaperMarket` replaces locale strings, and `Wallpaper` replaces `BingImageInfo`.

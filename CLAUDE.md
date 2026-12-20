# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A .NET library, published to NuGet as `BingWallpaper`, that fetches Bing's daily and Windows Spotlight wallpapers and downloads them. Version 2.0 is a breaking rewrite.

## Commands

```bash
dotnet build BingWallpaper.slnx
dotnet test --solution BingWallpaper.slnx
dotnet test --project tests/BingWallpaper.UnitTests
dotnet test --project tests/BingWallpaper.UnitTests -- --filter-method "*PartOfTheName*"
dotnet pack src/BingWallpaper -c Release          # .nupkg + .snupkg
dotnet format BingWallpaper.slnx

# Sample apps (call bing.com)
dotnet run --project samples/BingWallpaper.Sample.Console
dotnet run --project samples/BingWallpaper.Sample.WebApi   # Swagger UI at /swagger
```

- The library targets `net10.0` and `net11.0`; everything else targets `net11.0`. Building needs the .NET 11 SDK.
- Tests use xUnit v3 on Microsoft Testing Platform (`global.json`), so `dotnet test` takes `--solution` or `--project`. Unit tests use plain xUnit `Assert` (no assertion library) and a stub HTTP handler and need no network. Integration tests call live Bing and Spotlight. Run tests only when asked.
- The library treats warnings as errors, generates XML docs (so public members need comments) and is marked AOT-compatible.

## Architecture

Everything is in the single namespace `BingWallpaper`; folders only organise files (`.editorconfig` turns off IDE0130).

The public surface is `IBingWallpaperService`, the two installers, the models and the enums. Behind it:

- No service method throws. Each returns `Result<T>` (or `DownloadResult` per batch item) with a `WallpaperError`; cancellation is an error too. Code below the service may throw, and `Results/ResultCapture.cs` is the one place that converts.
- `IWallpaperProvider` is one source of wallpapers (`BingProvider`, `SpotlightProvider`). It returns the source-neutral `Wallpaper`, including every available size as `Images`.
- Providers read JSON with `ReadJsonAsync` (`Sources/HttpJson.cs`), so a dropped connection is a `Network` error and not a `FileSystem` one. `FileDownloader` keeps read and write failures apart for the same reason.
- `BingWallpaperService` validates arguments, picks the provider by `WallpaperSource`, chooses a size and runs batch downloads. An exception from the `progress` callback is ignored.
- `FileNaming` and `FileDownloader` name and write files. Callers never supply a file name, and an existing file is kept, so only a JPEG is ever saved.

A new source needs a `WallpaperSource` value, a provider, and registration in **both** `MServiceInstaller` (typed `HttpClient`) and `BingWallpaperInstaller` (static `HttpClient` shared by the providers).

The downloader has its own `HttpClient` with no timeout, because `DownloadOptions.ImageTimeout` is its limit. Typed clients are registered under names starting `BingWallpaper.` so they cannot clash with an app's own.

Enums use `UtilityVerse.Enum`: `[EnumVerseName]` is the readable text, and the generator adds `ToStr()`, `ToList()` and parsing. A new market also needs a line in each `switch` in `WallpaperMarketExtensions`.

## Bing API behaviour

Undocumented endpoint, observed 2026-12-19:

- At most 8 images per request, and any `idx` above 7 is treated as 7. `BingProvider` asks for the second page at `idx=7` and drops the overlap, giving at most 15.
- Some markets (en-AU, ko-KR, ru-RU, bn-BD, ar-SA) get a rest-of-world feed that titles every image `Info`; the caption is taken from `copyright` instead.
- Dates arrive as strings.

## Spotlight API behaviour

Undocumented endpoint, observed 2026-12-19:

- At most 4 images per request, chosen at random. `SpotlightProvider` calls until it has enough, at most 8 times.
- Each entry of `batchrsp.items` is JSON inside a string. Failures arrive in `batchrsp.errors` with a success status.
- ru-RU has no content and returns an error.
- An unreadable entry is skipped, and a later call that fails keeps what earlier calls returned.
- ko-KR, bn-BD and ar-SA title every image with the product name, translated in the last two; the caption is taken from `iconHoverText` instead.

## Publishing

- The package version is `PackageVersion` in `src/BingWallpaper/BingWallpaper.csproj`.
- `.github/workflows/ci.yml` builds, unit tests and packs on every PR and on pushes to `master` and `development`. A push to `master` also publishes to NuGet through trusted publishing, then tags `PackageVersion` and creates a GitHub release; an already published or released version is skipped. The release notes are the `## <PackageVersion>` section of `CHANGELOG.md`, and the build fails without one.
- `nuget.md` ships inside the package and `README.md` is the GitHub one. `nuget.md` covers only install and basic usage, in plain Markdown with no HTML (nuget.org does not render it, nor Mermaid or GitHub alerts). `README.md` is the full guide, so a change to install steps or the basic calls goes in both.

namespace BingWallpaper;

internal sealed class BingWallpaperService(IEnumerable<IWallpaperProvider> providers, FileDownloader downloader)
    : IBingWallpaperService
{
    public Task<Result<IReadOnlyList<Wallpaper>>> GetWallpapersAsync(
        WallpaperSource source,
        int count,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        CancellationToken cancellationToken = default)
    {
        var provider = providers.FirstOrDefault(p => p.Source == source);
        var problem = provider is null ? $"Unknown source: {source}."
            : count < 1 || count > provider.MaxCount ? $"Count must be from 1 to {provider.MaxCount}, not {count}."
            : !Enum.IsDefined(market) ? $"Unknown market: {market}."
            : null;

        return problem is null
            ? ResultCapture.CaptureAsync(() => provider!.GetAsync(count, market, cancellationToken), cancellationToken)
            : Task.FromResult(ResultCapture.Invalid<IReadOnlyList<Wallpaper>>(problem));
    }

    public Task<Result<string>> DownloadAsync(
        Wallpaper wallpaper,
        string directory,
        DownloadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new DownloadOptions();
        var problem = wallpaper is null ? "A wallpaper is required."
            : wallpaper.Id is null || wallpaper.Title is null
                || wallpaper.Images is null || wallpaper.Images.Any(i => i?.Url is null)
                ? "The wallpaper is missing its id, title or images."
            : Check(directory, options);
        if (problem is not null)
            return Task.FromResult(ResultCapture.Invalid<string>(problem));

        // The orientation must match; the resolution is the nearest one available.
        var image = wallpaper!.Images!
            .Where(i => i.Orientation == options.Orientation)
            .MinBy(i => Math.Abs(i.Resolution - options.Resolution));

        if (image is null)
        {
            var error = new WallpaperError(
                ErrorKind.ImageUnavailable, $"This wallpaper has no {options.Orientation.ToStr()} image.");
            return Task.FromResult(Result<string>.Failure(error));
        }

        return ResultCapture.CaptureAsync(
            () =>
            {
                var path = Path.GetFullPath(Path.Combine(directory, FileNaming.Create(wallpaper, image)));
                return downloader.DownloadAsync(image.Url, path, options.ImageTimeout, cancellationToken);
            },
            cancellationToken);
    }

    public async Task<Result<IReadOnlyList<DownloadResult>>> DownloadAllAsync(
        WallpaperSource source,
        int count,
        string directory,
        WallpaperMarket market = WallpaperMarket.UnitedStates,
        DownloadOptions? options = null,
        IProgress<DownloadResult>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // Checked before fetching, so bad arguments fail without a network call.
        options ??= new DownloadOptions();
        var problem = Check(directory, options);
        if (problem is not null)
            return ResultCapture.Invalid<IReadOnlyList<DownloadResult>>(problem);

        var fetched = await GetWallpapersAsync(source, count, market, cancellationToken).ConfigureAwait(false);
        if (!fetched.IsSuccess)
            return Result<IReadOnlyList<DownloadResult>>.Failure(fetched.Error);

        return await ResultCapture.CaptureAsync<IReadOnlyList<DownloadResult>>(
            async () =>
            {
                var wallpapers = fetched.Value;
                var results = new DownloadResult[wallpapers.Count];
                var parallel = new ParallelOptions
                {
                    MaxDegreeOfParallelism = options.MaxParallelDownloads,
                    CancellationToken = cancellationToken,
                };

                await Parallel.ForEachAsync(Enumerable.Range(0, wallpapers.Count), parallel, async (index, token) =>
                {
                    var wallpaper = wallpapers[index];
                    var download = await DownloadAsync(wallpaper, directory, options, token).ConfigureAwait(false);
                    results[index] = new DownloadResult(wallpaper, download.Value, download.Error);
                    Report(progress, results[index]);
                }).ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();
                return results;
            },
            cancellationToken).ConfigureAwait(false);
    }

    private static void Report(IProgress<DownloadResult>? progress, DownloadResult result)
    {
        try
        {
            progress?.Report(result);
        }
        catch (Exception)
        {
        }
    }

    // Returns what is wrong with the arguments, or null.
    private static string? Check(string directory, DownloadOptions options)
    {
        var timeout = options.ImageTimeout;

        if (string.IsNullOrWhiteSpace(directory))
            return "A directory is required.";
        if (options.MaxParallelDownloads < 1)
            return "MaxParallelDownloads must be at least 1.";
        if (timeout != Timeout.InfiniteTimeSpan && (timeout <= TimeSpan.Zero || timeout.TotalMilliseconds > int.MaxValue))
            return "ImageTimeout must be positive or infinite.";
        if (!Enum.IsDefined(options.Resolution) || !Enum.IsDefined(options.Orientation))
            return "Unknown resolution or orientation.";

        return null;
    }
}

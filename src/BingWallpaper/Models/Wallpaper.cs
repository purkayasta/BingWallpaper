namespace BingWallpaper;

/// <summary>One wallpaper from any source.</summary>
public sealed record Wallpaper
{
    /// <summary>Identifies the image within its source.</summary>
    public required string Id { get; init; }

    /// <summary>Where it came from.</summary>
    public required WallpaperSource Source { get; init; }

    /// <summary>The market it was requested for.</summary>
    public required WallpaperMarket Market { get; init; }

    /// <summary>Short title.</summary>
    public required string Title { get; init; }

    /// <summary>What the picture shows.</summary>
    public string? Description { get; init; }

    /// <summary>Who owns the picture. It is meant for wallpaper use only.</summary>
    public string? Copyright { get; init; }

    /// <summary>The start date the source reports, in UTC. In some markets this is the day before the local date.</summary>
    public DateOnly? Date { get; init; }

    /// <summary>A web page about the picture.</summary>
    public Uri? InfoLink { get; init; }

    /// <summary>The available sizes.</summary>
    public required IReadOnlyList<WallpaperImage> Images { get; init; }
}

/// <summary>One size of a wallpaper.</summary>
/// <param name="Resolution">Size class.</param>
/// <param name="Orientation">Orientation.</param>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Url">Absolute address of the image.</param>
public sealed record WallpaperImage(
    ImageResolution Resolution,
    ImageOrientation Orientation,
    int Width,
    int Height,
    Uri Url);

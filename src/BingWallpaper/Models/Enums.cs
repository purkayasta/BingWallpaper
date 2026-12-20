using UtilityVerse.Enum;

namespace BingWallpaper;

/// <summary>Where wallpapers come from.</summary>
[EnumVerse]
public enum WallpaperSource
{
    /// <summary>The Bing daily image.</summary>
    [EnumVerseName("Bing Daily")] Bing,

    /// <summary>
    /// Windows Spotlight. The selection is random, the images have no date and some markets, such as Russia,
    /// have none.
    /// </summary>
    [EnumVerseName("Windows Spotlight")] Spotlight,
}

/// <summary>Preferred image size. The nearest available size is used.</summary>
[EnumVerse]
public enum ImageResolution
{
    /// <summary>1366x768.</summary>
    [EnumVerseName("HD (1366x768)")] Hd,

    /// <summary>1920x1080.</summary>
    [EnumVerseName("Full HD (1920x1080)")] FullHd,

    /// <summary>3840x2160.</summary>
    [EnumVerseName("Ultra HD (3840x2160)")] UltraHd,
}

/// <summary>Image orientation.</summary>
[EnumVerse]
public enum ImageOrientation
{
    /// <summary>Wider than tall.</summary>
    [EnumVerseName("Landscape")] Landscape,

    /// <summary>Taller than wide.</summary>
    [EnumVerseName("Portrait")] Portrait,
}

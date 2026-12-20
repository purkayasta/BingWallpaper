using UtilityVerse.Enum;

namespace BingWallpaper;

/// <summary>Country and language of the wallpapers.</summary>
/// <remarks>Australia, Korea, Russia, Bangladesh and Saudi Arabia currently receive Bing's rest-of-world feed in English.</remarks>
[EnumVerse]
public enum WallpaperMarket
{
    /// <summary>en-US.</summary>
    [EnumVerseName("United States (English)")] UnitedStates,

    /// <summary>en-GB.</summary>
    [EnumVerseName("United Kingdom (English)")] UnitedKingdom,

    /// <summary>en-IN.</summary>
    [EnumVerseName("India (English)")] India,

    /// <summary>en-CA.</summary>
    [EnumVerseName("Canada (English)")] Canada,

    /// <summary>en-AU.</summary>
    [EnumVerseName("Australia (English)")] Australia,

    /// <summary>ja-JP.</summary>
    [EnumVerseName("Japan (Japanese)")] Japan,

    /// <summary>zh-CN.</summary>
    [EnumVerseName("China (Chinese)")] China,

    /// <summary>ko-KR.</summary>
    [EnumVerseName("Korea (Korean)")] Korea,

    /// <summary>de-DE.</summary>
    [EnumVerseName("Germany (German)")] Germany,

    /// <summary>fr-FR.</summary>
    [EnumVerseName("France (French)")] France,

    /// <summary>es-ES.</summary>
    [EnumVerseName("Spain (Spanish)")] Spain,

    /// <summary>it-IT.</summary>
    [EnumVerseName("Italy (Italian)")] Italy,

    /// <summary>pt-BR.</summary>
    [EnumVerseName("Brazil (Portuguese)")] Brazil,

    /// <summary>ru-RU.</summary>
    [EnumVerseName("Russia (Russian)")] Russia,

    /// <summary>bn-BD.</summary>
    [EnumVerseName("Bangladesh (Bangla)")] Bangladesh,

    /// <summary>ar-SA.</summary>
    [EnumVerseName("Saudi Arabia (Arabic)")] SaudiArabia,
}

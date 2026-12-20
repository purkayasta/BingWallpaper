namespace BingWallpaper;

/// <summary>Codes and names of a <see cref="WallpaperMarket"/>.</summary>
public static class WallpaperMarketExtensions
{
    /// <summary>The market code, such as <c>ja-JP</c>.</summary>
    public static string GetCode(this WallpaperMarket market) => market switch
    {
        WallpaperMarket.UnitedStates => "en-US",
        WallpaperMarket.UnitedKingdom => "en-GB",
        WallpaperMarket.India => "en-IN",
        WallpaperMarket.Canada => "en-CA",
        WallpaperMarket.Australia => "en-AU",
        WallpaperMarket.Japan => "ja-JP",
        WallpaperMarket.China => "zh-CN",
        WallpaperMarket.Korea => "ko-KR",
        WallpaperMarket.Germany => "de-DE",
        WallpaperMarket.France => "fr-FR",
        WallpaperMarket.Spain => "es-ES",
        WallpaperMarket.Italy => "it-IT",
        WallpaperMarket.Brazil => "pt-BR",
        WallpaperMarket.Russia => "ru-RU",
        WallpaperMarket.Bangladesh => "bn-BD",
        WallpaperMarket.SaudiArabia => "ar-SA",
        _ => throw new ArgumentOutOfRangeException(nameof(market), market, "Unknown market."),
    };

    /// <summary>The two-letter country code, such as <c>JP</c>.</summary>
    public static string GetCountryCode(this WallpaperMarket market) => market.GetCode()[3..];

    /// <summary>The country and language in that language.</summary>
    public static string GetNativeName(this WallpaperMarket market) => market switch
    {
        WallpaperMarket.UnitedStates => "English (United States)",
        WallpaperMarket.UnitedKingdom => "English (United Kingdom)",
        WallpaperMarket.India => "English (India)",
        WallpaperMarket.Canada => "English (Canada)",
        WallpaperMarket.Australia => "English (Australia)",
        WallpaperMarket.Japan => "日本 (日本語)",
        WallpaperMarket.China => "中国 (中文)",
        WallpaperMarket.Korea => "대한민국 (한국어)",
        WallpaperMarket.Germany => "Deutschland (Deutsch)",
        WallpaperMarket.France => "France (français)",
        WallpaperMarket.Spain => "España (español)",
        WallpaperMarket.Italy => "Italia (italiano)",
        WallpaperMarket.Brazil => "Brasil (português)",
        WallpaperMarket.Russia => "Россия (русский)",
        WallpaperMarket.Bangladesh => "বাংলাদেশ (বাংলা)",
        WallpaperMarket.SaudiArabia => "المملكة العربية السعودية (العربية)",
        _ => throw new ArgumentOutOfRangeException(nameof(market), market, "Unknown market."),
    };
}

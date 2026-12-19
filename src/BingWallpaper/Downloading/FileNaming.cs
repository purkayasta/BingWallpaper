using System.Globalization;
using System.Text;

namespace BingWallpaper;

internal static class FileNaming
{
    private const int MaxBytes = 255;

    // <date or id>_<market>_<title>_<width>x<height>.jpg
    public static string Create(Wallpaper wallpaper, WallpaperImage image)
    {
        var key = wallpaper.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                  ?? Truncate(Sanitize(wallpaper.Id), 100);
        var prefix = $"{key}_{wallpaper.Market.GetCode()}";
        var suffix = string.Create(CultureInfo.InvariantCulture, $"_{image.Width}x{image.Height}.jpg");

        var room = MaxBytes - Encoding.UTF8.GetByteCount(prefix) - Encoding.UTF8.GetByteCount(suffix) - 1;
        var title = Truncate(Sanitize(wallpaper.Title), room);

        return title.Length == 0 ? prefix + suffix : $"{prefix}_{title}{suffix}";
    }

    // Keeps letters and digits of any language and joins words with '-'.
    private static string Sanitize(string text)
    {
        var result = new StringBuilder(text.Length);
        var gap = false;

        foreach (var rune in text.EnumerateRunes())
        {
            var keep = Rune.IsLetterOrDigit(rune) || Rune.GetUnicodeCategory(rune)
                is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

            if (!keep)
            {
                gap = result.Length > 0;
                continue;
            }

            if (gap)
            {
                result.Append('-');
                gap = false;
            }

            result.Append(rune.ToString());
        }

        return result.ToString();
    }

    private static string Truncate(string text, int maxBytes)
    {
        var bytes = 0;
        var length = 0;

        foreach (var rune in text.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > maxBytes)
                break;
            length += rune.Utf16SequenceLength;
        }

        return text[..length];
    }
}

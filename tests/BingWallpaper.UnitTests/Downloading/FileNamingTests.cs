using System.Text;
using BingWallpaper.UnitTests.Support;

namespace BingWallpaper.UnitTests.Downloading;

public sealed class FileNamingTests
{
    private static readonly DateOnly Date = new(2026, 12, 19);

    [Theory]
    [InlineData("A black and white winter", "A-black-and-white-winter")]
    [InlineData("極夜を彩る温かな光", "極夜を彩る温かな光")]
    [InlineData("বাংলাদেশ", "বাংলাদেশ")]
    [InlineData("Glänzende Inspiration!", "Glänzende-Inspiration")]
    public void Create_TitleInAnyLanguage_KeepsItsLetters(string title, string expected)
    {
        var name = FileNaming.Create(TestService.Wallpaper(title, date: Date), TestService.Image());

        Assert.Equal($"2026-12-19_en-US_{expected}_1920x1080.jpg", name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?!/\\.")]
    public void Create_NoUsableTitle_LeavesItOut(string title)
    {
        var name = FileNaming.Create(TestService.Wallpaper(title, date: Date), TestService.Image());

        Assert.Equal("2026-12-19_en-US_1920x1080.jpg", name);
    }

    [Fact]
    public void Create_PathCharactersInIdAndTitle_CannotLeaveTheFolder()
    {
        var wallpaper = TestService.Wallpaper(title: "../../evil/name", id: "..\\..\\x");

        var name = FileNaming.Create(wallpaper, TestService.Image());

        Assert.Equal("x_en-US_evil-name_1920x1080.jpg", name);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("極")]
    [InlineData("𠀋")]
    public void Create_VeryLongTitle_StaysWithinTheByteLimit(string character)
    {
        var title = string.Concat(Enumerable.Repeat(character, 300));

        var name = FileNaming.Create(TestService.Wallpaper(title, date: Date), TestService.Image());

        Assert.InRange(Encoding.UTF8.GetByteCount(name), 250, 255);
        Assert.EndsWith("_1920x1080.jpg", name, StringComparison.Ordinal);
        Assert.DoesNotContain(Rune.ReplacementChar, name.EnumerateRunes());
    }
}

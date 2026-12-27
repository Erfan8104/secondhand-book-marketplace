using BookMarketplace.Application.Common;

namespace BookMarketplace.Tests.Unit;

public sealed class CatalogHelpersTests
{
    [Theory]
    [InlineData("علي  كريمي", "علی کریمی")]
    [InlineData("  جلد ۲ ", "جلد 2")]
    [InlineData("١٩٨٤", "1984")]
    public void Normalize_UnifiesPersianText(string input, string expected) =>
        Assert.Equal(expected, PersianText.Normalize(input));

    [Fact]
    public void NormalizeIsbn_RemovesSeparators() =>
        Assert.Equal(
            "9789643121",
            PersianText.NormalizeIsbn("۹۷۸-964 312-1"));

    [Fact]
    public void EscapeLike_MakesWildcardsLiteral() =>
        Assert.Equal("50\\%\\_", PersianText.EscapeLike("50%_"));

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
        "image/png")]
    [InlineData(
        new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 },
        "image/webp")]
    public void Detect_RecognizesAllowedImages(byte[] content, string expected) =>
        Assert.Equal(expected, ImageFormat.Detect(content)?.ContentType);

    [Fact]
    public void Detect_RejectsOtherContent() =>
        Assert.Null(ImageFormat.Detect("<svg onload=alert(1)>"u8));
}
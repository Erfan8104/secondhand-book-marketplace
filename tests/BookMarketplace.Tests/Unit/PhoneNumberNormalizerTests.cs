using BookMarketplace.Application.Common;
using Xunit;

namespace BookMarketplace.Tests.Unit;

public sealed class PhoneNumberNormalizerTests
{
    [Theory]
    [InlineData("09121234567")]
    [InlineData("9121234567")]
    [InlineData("+989121234567")]
    [InlineData("00989121234567")]
    [InlineData("+98 912 123 4567")]
    [InlineData("0912-123-4567")]
    [InlineData("(0912) 123 4567")]
    [InlineData("  09121234567  ")]
    [InlineData("۰۹۱۲۱۲۳۴۵۶۷")]
    [InlineData("٠٩١٢١٢٣٤٥٦٧")]
    public void TryNormalize_WithValidFormats_ReturnsE164(string input)
    {
        var result = PhoneNumberNormalizer.TryNormalize(
            input,
            out var normalized);

        Assert.True(result);
        Assert.Equal("+989121234567", normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("08123456789")]
    [InlineData("0912123456")]
    [InlineData("091212345678")]
    [InlineData("+9891212345678")]
    [InlineData("+14155552671")]
    [InlineData("09121234abc")]
    [InlineData("0912+1234567")]
    public void TryNormalize_WithInvalidInput_ReturnsFalse(string? input)
    {
        var result = PhoneNumberNormalizer.TryNormalize(
            input,
            out var normalized);

        Assert.False(result);
        Assert.Equal(string.Empty, normalized);
    }
}
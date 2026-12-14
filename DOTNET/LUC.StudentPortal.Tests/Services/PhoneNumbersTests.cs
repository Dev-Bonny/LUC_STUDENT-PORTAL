using LUC.StudentPortal.Services;

namespace LUC.StudentPortal.Tests.Services;

public class PhoneNumbersTests
{
    [Theory]
    [InlineData("0712345678", "+254712345678")]
    [InlineData("0712 345 678", "+254712345678")]
    [InlineData("0112345678", "+254112345678")]
    [InlineData("254712345678", "+254712345678")]
    [InlineData("+254712345678", "+254712345678")]
    [InlineData("+254 712 345 678", "+254712345678")]
    [InlineData("(0712) 345-678", "+254712345678")]
    [InlineData("+256700123456", "+256700123456")]
    public void TryNormalize_ValidNumber_ReturnsNormalisedForm(string input, string expected)
    {
        var ok = PhoneNumbers.TryNormalize(input, out var normalized);

        Assert.True(ok);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("0812345678")]
    [InlineData("abc")]
    [InlineData("0712345")]
    [InlineData("+25471234567")]
    [InlineData("+2547123456789")]
    public void TryNormalize_InvalidNumber_ReturnsFalse(string? input)
    {
        var ok = PhoneNumbers.TryNormalize(input, out var normalized);

        Assert.False(ok);
        Assert.Equal(string.Empty, normalized);
    }
}
using Treadix.Domain.Parsing;
using Xunit;

namespace Treadix.Tests.Domain;

public sealed class TireSizeParserTests
{
    [Theory]
    [InlineData("205/55R16 91V", 205, 55, 16, 91, "V", false)]
    [InlineData("205 55 16", 205, 55, 16, 0, "", false)] // Regression: legacy C++ misparsed 55 as radius
    [InlineData("215/75R17.5 126M", 215, 75, 17.5, 126, "M", false)]
    [InlineData("195R14C 106Q", 195, 0, 14, 106, "Q", true)]
    [InlineData("185/14C", 185, 0, 14, 0, "", true)]
    [InlineData("2055516", 205, 55, 16, 0, "", false)]
    [InlineData("2055516C", 205, 55, 16, 0, "", true)]
    [InlineData("19514C", 195, 0, 14, 0, "", true)]
    public void Parse_ValidInputs_ReturnsExpectedDimensions(
        string input, int width, int height, double radius, int loadIndex, string speedIndex, bool isCommercial)
    {
        var result = TireSizeParser.Parse(input);

        Assert.True(result.Ok, result.ErrorMessage);
        Assert.Equal(width, result.Width);
        Assert.Equal(height, result.Height);
        Assert.Equal((decimal)radius, result.Radius);
        Assert.Equal(loadIndex, result.LoadIndex);
        Assert.Equal(speedIndex, result.SpeedIndex);
        Assert.Equal(isCommercial, result.IsCommercial);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("INVALID")]
    [InlineData("999/55R16")]
    public void Parse_InvalidInputs_ReturnsFailure(string input)
    {
        var result = TireSizeParser.Parse(input);
        Assert.False(result.Ok);
    }

    [Fact]
    public void Format_And_NormalizeForSearch_WorkCorrectly()
    {
        Assert.Equal("205/55R16 91V", TireSizeParser.Format(205, 55, 16m, 91, "v"));
        Assert.Equal("195R14C", TireSizeParser.Format(195, 0, 14m, isCommercial: true));
        Assert.Equal("2055516", TireSizeParser.NormalizeForSearch("205/55 R16 91V"));
    }
}

public sealed class DotCodeParserTests
{
    [Fact]
    public void Parse_ValidDotCode_ExtractsWeekAndYear()
    {
        var r = DotCodeParser.Parse("2425", maxAllowedYear: 2027);
        Assert.True(r.Ok);
        Assert.Equal(24, r.Week);
        Assert.Equal(2025, r.Year);
    }

    [Fact]
    public void Parse_EmptyString_IsAllowedWithZeroDefaults()
    {
        var r = DotCodeParser.Parse("");
        Assert.True(r.Ok);
        Assert.Equal(0, r.Week);
        Assert.Equal(0, r.Year);
    }

    [Theory]
    [InlineData("0025")]
    [InlineData("5425")]
    [InlineData("2499")]
    [InlineData("123")]
    [InlineData("ABCD")]
    public void Parse_InvalidDotCode_ReturnsFailure(string input)
    {
        var r = DotCodeParser.Parse(input, maxAllowedYear: 2027);
        Assert.False(r.Ok);
    }
}

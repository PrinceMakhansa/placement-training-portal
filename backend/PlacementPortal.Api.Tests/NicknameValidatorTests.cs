using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class NicknameValidatorTests
{
    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(32, true)]
    [InlineData(33, false)]
    public void IsValid_EnforcesLengthBoundaries(int length, bool expected)
    {
        var nickname = new string('a', length);

        Assert.Equal(expected, NicknameValidator.IsValid(nickname));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValid_RejectsNullOrWhitespace(string? nickname)
    {
        Assert.False(NicknameValidator.IsValid(nickname));
    }

    [Theory]
    [InlineData("a_b")]
    [InlineData("123")]
    [InlineData("a1_b2")]
    [InlineData("_abc_")]
    public void IsValid_AcceptsLettersDigitsUnderscoreAndMixed(string nickname)
    {
        Assert.True(NicknameValidator.IsValid(nickname));
    }

    [Theory]
    [InlineData("ab-cd")]
    [InlineData("ab cd")]
    [InlineData("ab.cd")]
    [InlineData("ñbcd")]
    [InlineData("ab😀")]
    public void IsValid_RejectsDisallowedCharacters(string nickname)
    {
        Assert.False(NicknameValidator.IsValid(nickname));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("a_b")]
    [InlineData("123")]
    [InlineData("a1_b2")]
    [InlineData("_abc_")]
    public void Validate_ReturnsNullForValidNickname(string nickname)
    {
        Assert.Null(NicknameValidator.Validate(nickname));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ReturnsRequiredMessageForMissingNickname(string? nickname)
    {
        Assert.Equal("A nickname is required.", NicknameValidator.Validate(nickname));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ab-cd")]
    [InlineData("ab cd")]
    [InlineData("ab.cd")]
    [InlineData("ñbcd")]
    [InlineData("ab😀")]
    public void Validate_ReturnsFormatMessageForInvalidNickname(string nickname)
    {
        Assert.Equal(
            "A nickname must be 3 to 32 characters and may contain only letters, digits, or underscores.",
            NicknameValidator.Validate(nickname));
    }

    [Theory]
    [InlineData("abc\n")]
    [InlineData("abc\r")]
    [InlineData("abc\r\n")]
    public void IsValid_RejectsTrailingControlCharacters(string nickname)
    {
        Assert.False(NicknameValidator.IsValid(nickname));
    }

    [Fact]
    public void IsValid_RejectsNewlineAppendedToMaximumLength()
    {
        var nickname = new string('a', NicknameValidator.MaxLength) + "\n";

        Assert.False(NicknameValidator.IsValid(nickname));
    }

    [Fact]
    public void IsValid_AcceptsMaximumLengthWithoutNewline()
    {
        var nickname = new string('a', NicknameValidator.MaxLength);

        Assert.True(NicknameValidator.IsValid(nickname));
    }

    [Fact]
    public void Validate_ReturnsFormatMessageForTrailingNewline()
    {
        Assert.Equal(
            "A nickname must be 3 to 32 characters and may contain only letters, digits, or underscores.",
            NicknameValidator.Validate("abc\n"));
    }
}

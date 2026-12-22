using Neuround.Store.Api.Common;
using Xunit;

namespace Neuround.Store.Tests.Unit;

public class EmailValidatorTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("player123@gmail.com")]
    [InlineData("test.user@example.org")]
    [InlineData("USER@EXAMPLE.COM")]
    public void IsValid_WithValidEmail_ReturnsTrue(string email)
    {
        var result = EmailValidator.IsValid(email);

        Assert.True(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("user name@example.com")]
    [InlineData("user@example .com")]
    public void IsValid_WithInvalidEmail_ReturnsFalse(string email)
    {
        var result = EmailValidator.IsValid(email);

        Assert.False(result);
    }

    [Fact]
    public void IsValid_WithNull_ReturnsFalse()
    {
        var result = EmailValidator.IsValid(null);

        Assert.False(result);
    }

    [Fact]
    public void IsValid_WithEmailLongerThan255Characters_ReturnsFalse()
    {
        var email = new string('a', 244) + "@example.com";

        var result = EmailValidator.IsValid(email);

        Assert.False(result);
    }
}
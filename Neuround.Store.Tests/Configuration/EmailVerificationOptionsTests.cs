using System.ComponentModel.DataAnnotations;
using Neuround.Store.Api.Configuration;

namespace Neuround.Store.Tests.Configuration;

public class EmailVerificationOptionsTests
{
    private static bool IsValid(
        EmailVerificationOptions options)
    {
        var results = new List<ValidationResult>();

        return Validator.TryValidateObject(
            options,
            new ValidationContext(options),
            results,
            validateAllProperties: true);
    }

    [Fact]
    public void ValidOptions_PassValidation()
    {
        var options = new EmailVerificationOptions
        {
            HmacKey = Convert.ToBase64String(new byte[32]),
            CodeLifetimeMinutes = 30,
            MaxAttempts = 5
        };

        Assert.True(IsValid(options));
    }

    [Fact]
    public void EmptyHmacKey_FailsValidation()
    {
        var options = new EmailVerificationOptions
        {
            HmacKey = string.Empty
        };

        Assert.False(IsValid(options));
    }

    [Fact]
    public void InvalidBase64HmacKey_FailsValidation()
    {
        var options = new EmailVerificationOptions
        {
            HmacKey = "not-valid-base64!"
        };

        Assert.False(IsValid(options));
    }

    [Fact]
    public void HmacKeyShorterThan32Bytes_FailsValidation()
    {
        var options = new EmailVerificationOptions
        {
            HmacKey = Convert.ToBase64String(new byte[16])
        };

        Assert.False(IsValid(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidCodeLifetime_FailsValidation(int lifetime)
    {
        var options = new EmailVerificationOptions
        {
            HmacKey = Convert.ToBase64String(new byte[32]),
            CodeLifetimeMinutes = lifetime
        };

        Assert.False(IsValid(options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidMaxAttempts_FailsValidation(int attempts)
    {
        var options = new EmailVerificationOptions
        {
            HmacKey = Convert.ToBase64String(new byte[32]),
            MaxAttempts = attempts
        };

        Assert.False(IsValid(options));
    }
}
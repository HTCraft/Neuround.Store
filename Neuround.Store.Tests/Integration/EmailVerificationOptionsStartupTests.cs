using Neuround.Store.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Neuround.Store.Tests.Integration;

public class EmailVerificationOptionsStartupTests
{
    [Theory]
    [InlineData(
        "EmailVerification:HmacKey",
        "not-valid-base64!",
        "HmacKey")]
    [InlineData(
        "EmailVerification:HmacKey",
        "AAAAAAAAAAAAAAAAAAAAAA==",
        "HmacKey")]
    [InlineData(
        "EmailVerification:CodeLifetimeMinutes",
        "0",
        "CodeLifetimeMinutes")]
    [InlineData(
        "EmailVerification:MaxAttempts",
        "0",
        "MaxAttempts")]
    public void InvalidEmailVerificationOptions_PreventApplicationStartup(
        string configurationKey,
        string configurationValue,
        string expectedMember)
    {
        using var baseFactory = new NeuroundStoreWebApplicationFactory();

        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        [configurationKey] = configurationValue
                    });
            });
        });

        var exception = Record.Exception(
            () => factory.CreateClient());

        Assert.NotNull(exception);

        var exceptionText = exception!.ToString();

        Assert.Contains(
            "EmailVerificationOptions",
            exceptionText);

        Assert.Contains(
            expectedMember,
            exceptionText);
    }
}
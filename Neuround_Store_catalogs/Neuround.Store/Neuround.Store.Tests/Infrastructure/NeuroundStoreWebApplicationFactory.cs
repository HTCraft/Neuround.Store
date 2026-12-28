
using Neuround.Store.Api.Configuration;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Neuround.Store.Api.Inventory;

namespace Neuround.Store.Tests.Infrastructure;

public class NeuroundStoreWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public const string TestIssuer = "Neuround.Store.Tests";
    public const string TestAudience = "Neuround.Store.Tests.Client";

    public const string TestSigningKey =
        "MDEyMzQ1Njc4OUFCQ0RFRjAxMjM0NTY3ODlBQkNERUY=";

    private readonly TestEmailSender _testEmailSender;

    public NeuroundStoreWebApplicationFactory(bool emailSenderShouldFail = false)
    {
        _testEmailSender = new TestEmailSender(emailSenderShouldFail);
    }

    public int SentEmailCount => _testEmailSender.SentEmailCount;


    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var secretsConfiguration = new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .Build();

        var testConnectionString = secretsConfiguration
            .GetConnectionString("NeuroundStoreTests");

        if (string.IsNullOrWhiteSpace(testConnectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:NeuroundStoreTests is not configured in User Secrets.");
        }

        builder.UseSetting(
            "ConnectionStrings:NeuroundStoreDatabase",
            testConnectionString);

        builder.UseSetting("Jwt:Issuer", TestIssuer);
        builder.UseSetting("Jwt:Audience", TestAudience);
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Jwt:AccessTokenLifetimeMinutes", "15");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Email:SmtpHost"] = "localhost",
                    ["Email:SmtpPort"] = "2525",
                    ["Email:SmtpUser"] = "test",
                    ["Email:SmtpPassword"] = "test",
                    ["Email:FromEmail"] = "test@example.com",

                    ["EmailVerification:HmacKey"] =
                        "SG9uQ2hlc3NUZXN0RW1haWxIbWFjS2V5MDEyMzQ1Njc4"
                });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<NeuroundStoreDbContext>>();
            services.RemoveAll<NeuroundStoreDbContext>();
            services.RemoveAll<
                IDbContextOptionsConfiguration<NeuroundStoreDbContext>>();

            services.AddDbContext<NeuroundStoreDbContext>((serviceProvider, options) =>
            {
                var configuration = serviceProvider
                    .GetRequiredService<IConfiguration>();

                var connectionString = configuration
                    .GetConnectionString("NeuroundStoreDatabase");

                options
    .UseSqlServer(connectionString)
    .AddInterceptors(new AppendOnlyInterceptor());
            });

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(_testEmailSender);
        });
    }

    private sealed class TestEmailSender(bool shouldFail) : IEmailSender
    {
        private int _sentEmailCount;

        public int SentEmailCount => _sentEmailCount;

        public Task SendAsync(
            string toEmail,
            string subject,
            string textBody,
            string? htmlBody = null,
            CancellationToken cancellationToken = default)
        {
            if (shouldFail)
            {
                throw new InvalidOperationException(
                    "Simulated email delivery failure.");
            }

            Interlocked.Increment(ref _sentEmailCount);

            return Task.CompletedTask;
        }
    }
}

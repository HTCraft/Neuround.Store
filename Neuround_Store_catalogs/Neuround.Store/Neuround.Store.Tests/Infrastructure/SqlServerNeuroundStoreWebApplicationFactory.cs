using Neuround.Store.Api.Configuration;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Data.SqlClient;
using Neuround.Store.Api.Inventory;

namespace Neuround.Store.Tests.Infrastructure;

public class SqlServerNeuroundStoreWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public const string TestIssuer = "Neuround.Store.Tests";
    public const string TestAudience = "Neuround.Store.Tests.Client";

    public const string TestSigningKey =
        "MDEyMzQ1Njc4OUFCQ0RFRjAxMjM0NTY3ODlBQkNERUY=";

    private static readonly SemaphoreSlim MigrationLock = new(1, 1);

    private readonly string _connectionString;
    private readonly TestEmailSender _testEmailSender;

    public SqlServerNeuroundStoreWebApplicationFactory(
        bool emailSenderShouldFail = false)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .AddEnvironmentVariables()
            .Build();

        _connectionString =
            configuration.GetConnectionString("NeuroundStoreTests")
            ?? throw new InvalidOperationException(
                "NeuroundStoreTests connection string is not configured.");

        var connectionStringBuilder =
            new SqlConnectionStringBuilder(_connectionString);

        if (!string.Equals(
                connectionStringBuilder.InitialCatalog,
                "NeuroundStore_Tests",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "SQL Server integration tests may use only NeuroundStore_Tests.");
        }

        _testEmailSender = new TestEmailSender(emailSenderShouldFail);
    }

    public int SentEmailCount => _testEmailSender.SentEmailCount;

    public async Task EnsureDatabaseMigratedAsync()
    {
        await MigrationLock.WaitAsync();

        try
        {
            await using var scope =
                Services.CreateAsyncScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<NeuroundStoreDbContext>();

            var databaseName =
                dbContext.Database.GetDbConnection().Database;

            if (!string.Equals(
                    databaseName,
                    "NeuroundStore_Tests",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Refusing to migrate a database other than NeuroundStore_Tests.");
            }

            await dbContext.Database.MigrateAsync();
        }
        finally
        {
            MigrationLock.Release();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting(
            "ConnectionStrings:NeuroundStoreDatabase",
            _connectionString);

        builder.UseSetting("Jwt:Issuer", TestIssuer);
        builder.UseSetting("Jwt:Audience", TestAudience);
        builder.UseSetting("Jwt:SigningKey", TestSigningKey);
        builder.UseSetting("Jwt:AccessTokenLifetimeMinutes", "15");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:NeuroundStoreDatabase"] =
                    _connectionString,

                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:AccessTokenLifetimeMinutes"] = "15",

                ["Email:SmtpHost"] = "localhost",
                ["Email:SmtpPort"] = "2525",
                ["Email:SmtpUser"] = "test",
                ["Email:SmtpPassword"] = "test",
                ["Email:FromEmail"] = "test@example.com",

                ["EmailVerification:HmacKey"] =
                    "SG9uQ2hlc3NUZXN0RW1haWxIbWFjS2V5MDEyMzQ1Njc4"
            };

            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<NeuroundStoreDbContext>>();
            services.RemoveAll<NeuroundStoreDbContext>();
            services.RemoveAll<
                IDbContextOptionsConfiguration<NeuroundStoreDbContext>>();

            services.AddDbContext<NeuroundStoreDbContext>(options =>
                options
                    .UseSqlServer(_connectionString)
                    .AddInterceptors(new AppendOnlyInterceptor()));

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

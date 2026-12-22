using Neuround.Store.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Neuround.Store.Tests.Integration;

public class SqlServerConnectionTests
{
    [Fact]
    public async Task CanConnectToDedicatedTestDatabase()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("NeuroundStoreTests");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            "NeuroundStoreTests connection string is not configured.");

        var options = new DbContextOptionsBuilder<NeuroundStoreDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var dbContext = new NeuroundStoreDbContext(options);

        var canConnect = await dbContext.Database.CanConnectAsync();

        Assert.True(
            canConnect,
            "Cannot connect to the NeuroundStoreTests database.");

        var databaseName =
            dbContext.Database.GetDbConnection().Database;

        Assert.Equal("NeuroundStore_Tests", databaseName);
    }

    [Fact]
    public async Task AppliesMigrationsToDedicatedTestDatabase()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("NeuroundStoreTests");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            "NeuroundStoreTests connection string is not configured.");

        var options = new DbContextOptionsBuilder<NeuroundStoreDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var dbContext = new NeuroundStoreDbContext(options);

        var databaseName =
            dbContext.Database.GetDbConnection().Database;

        Assert.Equal("NeuroundStore_Tests", databaseName);

        await dbContext.Database.MigrateAsync();

        var pendingMigrations =
            await dbContext.Database.GetPendingMigrationsAsync();

        Assert.Empty(pendingMigrations);
    }
}
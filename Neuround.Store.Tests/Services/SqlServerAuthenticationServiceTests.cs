
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Services;
using Neuround.Store.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Neuround.Store.Tests.Services;

public class SqlServerAuthenticationServiceTests
{
    private const string CorrectPassword = "ValidPassword123!";
    private const string WrongPassword = "WrongPassword123!";

    [Fact]
    public async Task Login_WithFiveWrongPasswords_SetsLockout()
    {
        using var factory = new SqlServerNeuroundStoreWebApplicationFactory();
        await factory.EnsureDatabaseMigratedAsync();

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var user = await CreateUserAsync(dbContext);

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        for (var i = 0; i < 5; i++)
        {
            var result = await authenticationService.LoginAsync(
                new LoginRequest
                {
                    Email = user.Email,
                    Password = WrongPassword
                },
                CancellationToken.None);

            Assert.Null(result);
        }

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(5, user.FailedLoginAttempts);
        Assert.NotNull(user.LockoutEndUtc);

        var now = DateTime.UtcNow;

        Assert.True(user.LockoutEndUtc > now.AddMinutes(14));
        Assert.True(user.LockoutEndUtc <= now.AddMinutes(15));
    }

    [Fact]
    public async Task Login_DuringLockout_DoesNotAllowLoginOrExtendLockout()
    {
        using var factory = new SqlServerNeuroundStoreWebApplicationFactory();
        await factory.EnsureDatabaseMigratedAsync();

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var user = await CreateUserAsync(
            dbContext,
            failedLoginAttempts: 5,
            lockoutEndUtc: DateTime.UtcNow.AddMinutes(15));

        // Capture the timestamp as stored by SQL Server.
        await dbContext.Entry(user).ReloadAsync();
        var originalLockoutEndUtc = user.LockoutEndUtc;

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new LoginRequest
            {
                Email = user.Email,
                Password = CorrectPassword
            },
            CancellationToken.None);

        Assert.Null(result);

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(5, user.FailedLoginAttempts);
        Assert.Equal(originalLockoutEndUtc, user.LockoutEndUtc);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ResetsFailedAttemptsAndLockout()
    {
        using var factory = new SqlServerNeuroundStoreWebApplicationFactory();
        await factory.EnsureDatabaseMigratedAsync();

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var user = await CreateUserAsync(
            dbContext,
            failedLoginAttempts: 3);

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new LoginRequest
            {
                Email = user.Email,
                Password = CorrectPassword
            },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockoutEndUtc);
        Assert.NotNull(user.LastLoginAtUtc);
    }

    [Fact]
    public async Task Login_AfterLockoutExpires_AllowsLogin()
    {
        using var factory = new SqlServerNeuroundStoreWebApplicationFactory();
        await factory.EnsureDatabaseMigratedAsync();

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var user = await CreateUserAsync(
            dbContext,
            failedLoginAttempts: 5,
            lockoutEndUtc: DateTime.UtcNow.AddMinutes(-1));

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new LoginRequest
            {
                Email = user.Email,
                Password = CorrectPassword
            },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockoutEndUtc);
        Assert.NotNull(user.LastLoginAtUtc);
    }

    [Fact]
    public async Task Login_WithWrongPasswordAfterLockoutExpires_RestartsCounter()
    {
        using var factory = new SqlServerNeuroundStoreWebApplicationFactory();
        await factory.EnsureDatabaseMigratedAsync();

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var user = await CreateUserAsync(
            dbContext,
            failedLoginAttempts: 5,
            lockoutEndUtc: DateTime.UtcNow.AddMinutes(-1));

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new LoginRequest
            {
                Email = user.Email,
                Password = WrongPassword
            },
            CancellationToken.None);

        Assert.Null(result);

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(1, user.FailedLoginAttempts);
        Assert.Null(user.LockoutEndUtc);
    }

    private static async Task<UserAccount> CreateUserAsync(
        NeuroundStoreDbContext dbContext,
        int failedLoginAttempts = 0,
        DateTime? lockoutEndUtc = null)
    {
        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"pg-{uniqueId}@example.com";
        var userName = $"PgUser{uniqueId}";

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = true,
            FailedLoginAttempts = failedLoginAttempts,
            LockoutEndUtc = lockoutEndUtc,
            CreatedAtUtc = DateTime.UtcNow
        };

        var passwordHasher = new PasswordHasher<UserAccount>();

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            CorrectPassword);

        dbContext.UserAccounts.Add(user);
        await dbContext.SaveChangesAsync();

        return user;
    }
}

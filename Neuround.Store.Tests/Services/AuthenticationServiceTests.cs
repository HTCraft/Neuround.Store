using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Services;
using Neuround.Store.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Neuround.Store.Tests.Services;

public class AuthenticationServiceTests
{
    [Fact]
    public async Task Login_WithFiveWrongPasswords_SetsLockout()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();

        const string correctPassword = "ValidPassword123!";

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"lockout-{uniqueId}@example.com";
        var userName = $"Unverified{uniqueId}";

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var passwordHasher = new PasswordHasher<UserAccount>();

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            correctPassword);

        dbContext.UserAccounts.Add(user);
        await dbContext.SaveChangesAsync();

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var startTime = DateTime.UtcNow;

        for (var i = 0; i < 5; i++)
        {
            var result = await authenticationService.LoginAsync(
                new Neuround.Store.Api.Contracts.LoginRequest
                {
                    Email = email,
                    Password = "WrongPassword123!"
                },
                CancellationToken.None);

            Assert.Null(result);
        }

        var updatedUser = await dbContext.UserAccounts
            .SingleAsync(x => x.Id == user.Id);

        Assert.Equal(5, updatedUser.FailedLoginAttempts);
        Assert.NotNull(updatedUser.LockoutEndUtc);

        var now = DateTime.UtcNow;

        Assert.True(updatedUser.LockoutEndUtc > now.AddMinutes(14));
        Assert.True(updatedUser.LockoutEndUtc <= now.AddMinutes(15));
    }

    [Fact]
    public async Task Login_DuringLockout_DoesNotAllowLoginOrExtendLockout()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();

        var email = $"locked-{Guid.NewGuid():N}@example.com";
        const string correctPassword = "ValidPassword123!";

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var passwordHasher = new PasswordHasher<UserAccount>();

        var lockoutEndUtc = DateTime.UtcNow.AddMinutes(15);

        var uniqueId = Guid.NewGuid().ToString("N");
        var userName = $"Unverified{uniqueId}";

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = true,
            FailedLoginAttempts = 5,
            LockoutEndUtc = lockoutEndUtc,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            correctPassword);

        dbContext.UserAccounts.Add(user);
        await dbContext.SaveChangesAsync();

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new Neuround.Store.Api.Contracts.LoginRequest
            {
                Email = email,
                Password = correctPassword
            },
            CancellationToken.None);

        Assert.Null(result);

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(5, user.FailedLoginAttempts);
        Assert.NotNull(user.LockoutEndUtc);

        Assert.InRange(
            Math.Abs((lockoutEndUtc - user.LockoutEndUtc.Value).Ticks),
            0L,
            10L);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ResetsFailedAttemptsAndLockout()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();

        const string correctPassword = "ValidPassword123!";

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"reset-lockout-{uniqueId}@example.com";
        var userName = $"Unverified{uniqueId}";

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var passwordHasher = new PasswordHasher<UserAccount>();

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = true,
            FailedLoginAttempts = 3,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            correctPassword);

        dbContext.UserAccounts.Add(user);
        await dbContext.SaveChangesAsync();

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new Neuround.Store.Api.Contracts.LoginRequest
            {
                Email = email,
                Password = correctPassword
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
        using var factory = new NeuroundStoreWebApplicationFactory();

        const string correctPassword = "ValidPassword123!";

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"expired-lockout-{uniqueId}@example.com";
        var userName = $"Unverified{uniqueId}";

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var passwordHasher = new PasswordHasher<UserAccount>();

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = true,
            FailedLoginAttempts = 5,
            LockoutEndUtc = DateTime.UtcNow.AddMinutes(-1),
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            correctPassword
            );

        dbContext.UserAccounts.Add(user);
        await dbContext.SaveChangesAsync();

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new Neuround.Store.Api.Contracts.LoginRequest
            {
                Email = email,
                Password = correctPassword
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
        using var factory = new NeuroundStoreWebApplicationFactory();

        const string correctPassword = "ValidPassword123!";
        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"restart-counter-{uniqueId}@example.com";
        var userName = $"Unverified{uniqueId}";

        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var passwordHasher = new PasswordHasher<UserAccount>();

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = true,
            FailedLoginAttempts = 5,
            LockoutEndUtc = DateTime.UtcNow.AddMinutes(-1),
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            correctPassword);

        dbContext.UserAccounts.Add(user);
        await dbContext.SaveChangesAsync();

        var authenticationService = scope.ServiceProvider
            .GetRequiredService<AuthenticationService>();

        var result = await authenticationService.LoginAsync(
            new Neuround.Store.Api.Contracts.LoginRequest
            {
                Email = email,
                Password = "WrongPassword123!"
            },
            CancellationToken.None);

        Assert.Null(result);

        await dbContext.Entry(user).ReloadAsync();

        Assert.Equal(1, user.FailedLoginAttempts);
        Assert.Null(user.LockoutEndUtc);
    }
    private sealed class TestAuditLogger : IAuditLogger
    {
        public Task WriteLogAsync(AuditLogEntry entry)
        {
            return Task.CompletedTask;
        }
    }
}


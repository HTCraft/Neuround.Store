
using Neuround.Store.Api.Configuration;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using Xunit;

namespace Neuround.Store.Tests.Unit;

public class AuthenticationServiceTests
{
    private const string TestKey =
        "MDEyMzQ1Njc4OUFCQ0RFRjAxMjM0NTY3ODlBQkNERUY=";

    private readonly PasswordHasher<UserAccount> _passwordHasher = new();

    private sealed class TestAuditLogger : IAuditLogger
    {
        public Task WriteLogAsync(AuditLogEntry entry)
        {
            return Task.CompletedTask;
        }
    }

    private AuthenticationService CreateService(
        NeuroundStoreDbContext dbContext)
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "Neuround.Store.Tests",
            Audience = "Neuround.Store.Tests.Client",
            SigningKey = TestKey,
            AccessTokenLifetimeMinutes = 15
        });

        var tokenService = new JwtTokenService(jwtOptions);
        var refreshTokenService = new RefreshTokenService(dbContext);
        var auditLogger = new TestAuditLogger();

        return new AuthenticationService(
            dbContext,
            _passwordHasher,
            tokenService,
            refreshTokenService,
            auditLogger);
    }

    private async Task<NeuroundStoreDbContext> CreateDbContextAsync()
    {
        var options = new DbContextOptionsBuilder<NeuroundStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new NeuroundStoreDbContext(options);
    }

    private UserAccount CreateUser(
        string email,
        string password,
        bool isEmailVerified = true)
    {
        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            UserName = "TestUser",
            NormalizedUserName = "TESTUSER",
            IsEmailVerified = isEmailVerified,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            password);

        return user;
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsJwt()
    {
        await using var db = await CreateDbContextAsync();

        var user = CreateUser(
            "test@example.com",
            "CorrectPassword123!");

        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.LoginAsync(
            new LoginRequest
            {
                Email = "test@example.com",
                Password = "CorrectPassword123!"
            },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal("Bearer", result.TokenType);
        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.AccessToken);

        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.True(result.RefreshTokenExpiresAtUtc > DateTime.UtcNow);
        Assert.InRange(
            (result.RefreshTokenExpiresAtUtc - DateTime.UtcNow).TotalDays,
            6.99,
            7.01);

        var savedRefreshToken = await db.RefreshTokens
            .SingleAsync(x => x.UserId == user.Id);

        Assert.NotEqual(
            result.RefreshToken,
            savedRefreshToken.TokenHash);

        Assert.Equal(
            RefreshTokenService.HashToken(result.RefreshToken),
            savedRefreshToken.TokenHash);

        Assert.Equal(
            result.RefreshTokenExpiresAtUtc,
            savedRefreshToken.ExpiresAtUtc);

        Assert.NotEqual(Guid.Empty, savedRefreshToken.FamilyId);
        Assert.Null(savedRefreshToken.RevokedAtUtc);
        Assert.Null(savedRefreshToken.ReplacedByTokenId);

        Assert.Equal(user.Id.ToString(), token.Subject);
        Assert.Equal("test@example.com", token.Claims
            .Single(x => x.Type == JwtRegisteredClaimNames.Email).Value);

        Assert.Equal("Neuround.Store.Tests", token.Issuer);
        Assert.Contains(
            "Neuround.Store.Tests.Client",
            token.Audiences);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsNull()
    {
        await using var db = await CreateDbContextAsync();

        db.UserAccounts.Add(CreateUser(
            "test@example.com",
            "CorrectPassword123!"));

        await db.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.LoginAsync(
            new LoginRequest
            {
                Email = "test@example.com",
                Password = "WrongPassword123!"
            },
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ReturnsNull()
    {
        await using var db = await CreateDbContextAsync();

        var service = CreateService(db);

        var result = await service.LoginAsync(
            new LoginRequest
            {
                Email = "unknown@example.com",
                Password = "SomePassword123!"
            },
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_WithUnverifiedEmail_ThrowsException()
    {
        await using var db = await CreateDbContextAsync();

        db.UserAccounts.Add(CreateUser(
            "test@example.com",
            "CorrectPassword123!",
            isEmailVerified: false));

        await db.SaveChangesAsync();

        var service = CreateService(db);

        await Assert.ThrowsAsync<EmailNotVerifiedException>(
            () => service.LoginAsync(
                new LoginRequest
                {
                    Email = "test@example.com",
                    Password = "CorrectPassword123!"
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_NormalizesEmailBeforeLookup()
    {
        await using var db = await CreateDbContextAsync();

        db.UserAccounts.Add(CreateUser(
            "test@example.com",
            "CorrectPassword123!"));

        await db.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.LoginAsync(
            new LoginRequest
            {
                Email = "  TEST@EXAMPLE.COM  ",
                Password = "CorrectPassword123!"
            },
            CancellationToken.None);

        Assert.NotNull(result);
    }
}

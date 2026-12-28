
using System.Text.Json;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Services;

public class AuthenticationService
{
    private const int MaxFailedLoginAttempts = 5;

    private static readonly TimeSpan LockoutDuration =
        TimeSpan.FromMinutes(15);

    private readonly NeuroundStoreDbContext _dbContext;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly JwtTokenService _jwtTokenService;
    private readonly RefreshTokenService _refreshTokenService;
    private readonly IAuditLogger _auditLogger;

    public AuthenticationService(
        NeuroundStoreDbContext dbContext,
        IPasswordHasher<UserAccount> passwordHasher,
        JwtTokenService jwtTokenService,
        RefreshTokenService refreshTokenService,
        IAuditLogger auditLogger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _auditLogger = auditLogger;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                x => x.NormalizedEmail == normalizedEmail,
                cancellationToken);

        if (user is null)
        {
            await WriteAuditAsync(
                "Authentication.Login",
                "Failure",
                metadata: new { Reason = "UserNotFound" });

            return null;
        }

        var now = DateTime.UtcNow;

        if (user.LockoutEndUtc > now)
        {
            await WriteAuditAsync(
                "Authentication.Login",
                "Failure",
                user.Id,
                new { Reason = "AccountLocked" },
                actorUserId: user.Id);

            return null;
        }

        if (user.LockoutEndUtc.HasValue)
        {
            user.LockoutEndUtc = null;
            user.FailedLoginAttempts = 0;
        }

        var passwordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;

            if (user.FailedLoginAttempts >= MaxFailedLoginAttempts)
            {
                user.LockoutEndUtc = now.Add(LockoutDuration);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await WriteAuditAsync(
                "Authentication.Login",
                "Failure",
                user.Id,
                new
                {
                    Reason = "InvalidPassword",
                    user.FailedLoginAttempts,
                    IsLockedOut = user.LockoutEndUtc.HasValue
                },
                actorUserId: user.Id);

            return null;
        }

        if (!user.IsEmailVerified)
        {
            await WriteAuditAsync(
                "Authentication.Login",
                "Failure",
                user.Id,
                new { Reason = "EmailNotVerified" },
                actorUserId: user.Id);

            throw new EmailNotVerifiedException();
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;

        if (passwordResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);
        }

        user.LastLoginAtUtc = now;

        var accessToken = _jwtTokenService.CreateAccessToken(user);

        var familyId = Guid.NewGuid();

        var generatedRefreshToken =
            _refreshTokenService.CreateRefreshToken(user.Id, familyId);

        _dbContext.RefreshTokens.Add(generatedRefreshToken.Entity);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await WriteAuditAsync(
            "Authentication.Login",
            "Success",
            user.Id,
            actorUserId: user.Id);

        return new LoginResponse
        {
            AccessToken = accessToken.AccessToken,
            TokenType = "Bearer",
            ExpiresAtUtc = accessToken.ExpiresAtUtc,
            RefreshToken = generatedRefreshToken.PlainTextToken,
            RefreshTokenExpiresAtUtc =
                generatedRefreshToken.Entity.ExpiresAtUtc
        };
    }

    public async Task<RefreshResponse?> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var rotationResult =
            await _refreshTokenService.RotateRefreshTokenAsync(
                request.RefreshToken,
                cancellationToken);

        if (!rotationResult.Success ||
            rotationResult.RefreshToken is null ||
            rotationResult.PlainTextToken is null ||
            rotationResult.User is null)
        {
            await WriteAuditAsync(
                "Authentication.Refresh",
                "Failure",
                metadata: new { Reason = "InvalidRefreshToken" });

            return null;
        }

        var accessToken = _jwtTokenService.CreateAccessToken(
            rotationResult.User);

        await WriteAuditAsync(
            "Authentication.Refresh",
            "Success",
            rotationResult.User.Id,
            actorUserId: rotationResult.User.Id);

        return new RefreshResponse
        {
            AccessToken = accessToken.AccessToken,
            TokenType = "Bearer",
            ExpiresAtUtc = accessToken.ExpiresAtUtc,
            RefreshToken = rotationResult.PlainTextToken,
            RefreshTokenExpiresAtUtc =
                rotationResult.RefreshToken.ExpiresAtUtc
        };
    }

    private Task WriteAuditAsync(
        string action,
        string result,
        Guid? entityId = null,
        object? metadata = null,
        Guid? actorUserId = null)
    {
        return _auditLogger.WriteLogAsync(new AuditLogEntry
        {
            Action = action,
            Result = result,
            EntityType = "UserAccount",
            EntityId = entityId?.ToString(),
            ActorUserId = actorUserId,
            Metadata = metadata is null
                ? null
                : JsonSerializer.Serialize(metadata)
        });
    }
}

public class EmailNotVerifiedException : Exception
{
    public EmailNotVerifiedException()
        : base("Email address has not been verified.")
    {
    }
}

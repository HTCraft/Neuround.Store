
using System.Security.Cryptography;
using System.Text;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Services;

public class RefreshTokenService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(7);

    private readonly NeuroundStoreDbContext _dbContext;

    public RefreshTokenService(NeuroundStoreDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public GeneratedRefreshToken CreateRefreshToken(Guid userId, Guid familyId)
    {
        var plainToken = GenerateToken();
        var now = DateTime.UtcNow;

        var refreshToken = new RefreshToken
        {
            UserId = userId,
            TokenHash = HashToken(plainToken),
            FamilyId = familyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(TokenLifetime)
        };

        return new GeneratedRefreshToken(refreshToken, plainToken);
    }

    public async Task<RefreshResult> RotateRefreshTokenAsync(
        string plainTextToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(plainTextToken))
        {
            return RefreshResult.Failed();
        }

        var tokenHash = HashToken(plainTextToken);
        var now = DateTime.UtcNow;

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var token = await _dbContext.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM RefreshTokens WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE TokenHash = {tokenHash}")
            .SingleOrDefaultAsync(cancellationToken);

        if (token is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RefreshResult.Failed();
        }

        // Detect reuse before checking expiration.
        if (token.RevokedAtUtc is not null)
        {
            if (token.ReplacedByTokenId is not null)
            {
                await RevokeActiveFamilyTokensAsync(
                    token.FamilyId,
                    now,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }
            else
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return RefreshResult.Failed();
        }

        if (token.ExpiresAtUtc <= now)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RefreshResult.Failed();
        }

        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                item => item.Id == token.UserId,
                cancellationToken);

        if (user is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RefreshResult.Failed();
        }

        var generatedToken = CreateRefreshToken(
            token.UserId,
            token.FamilyId);

        token.RevokedAtUtc = now;
        token.ReplacedByTokenId = generatedToken.Entity.Id;

        _dbContext.RefreshTokens.Add(generatedToken.Entity);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RefreshResult.Succeeded(
            generatedToken.Entity,
            generatedToken.PlainTextToken,
            user);
    }

    public async Task<bool> RevokeFamilyAsync(
        string plainTextToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(plainTextToken))
        {
            return false;
        }

        var tokenHash = HashToken(plainTextToken);
        var now = DateTime.UtcNow;

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var token = await _dbContext.RefreshTokens
            .FromSqlInterpolated(
                $"SELECT * FROM RefreshTokens WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE TokenHash = {tokenHash}")
            .SingleOrDefaultAsync(cancellationToken);

        if (token is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await RevokeActiveFamilyTokensAsync(
            token.FamilyId,
            now,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private async Task RevokeActiveFamilyTokensAsync(
        Guid familyId,
        DateTime revokedAtUtc,
        CancellationToken cancellationToken)
    {
        var activeFamilyTokens = await _dbContext.RefreshTokens
            .Where(item =>
                item.FamilyId == familyId &&
                item.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var familyToken in activeFamilyTokens)
        {
            familyToken.RevokedAtUtc = revokedAtUtc;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(randomBytes);
    }

    public static string HashToken(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }

    public record GeneratedRefreshToken(
        RefreshToken Entity,
        string PlainTextToken);

    public record RefreshResult(
        bool Success,
        RefreshToken? RefreshToken,
        string? PlainTextToken,
        UserAccount? User)
    {
        public static RefreshResult Failed()
            => new(false, null, null, null);

        public static RefreshResult Succeeded(
            RefreshToken refreshToken,
            string plainTextToken,
            UserAccount user)
            => new(true, refreshToken, plainTextToken, user);
    }
}

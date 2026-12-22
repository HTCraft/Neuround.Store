using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
using Neuround.Store.Api.Contracts;
using Microsoft.AspNetCore.Identity;

namespace Neuround.Store.Tests.Integration;

public class RefreshTokenServiceTests
{
    [Fact]
    public async Task RotateRefreshTokenAsync_WithValidToken_RotatesTokenInSameFamily()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();

        var plainToken = "test-refresh-token";
        var tokenHash = RefreshTokenService.HashToken(plainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.Add(new RefreshToken
                {
                    UserId = userId,
                    TokenHash = tokenHash,
                    FamilyId = familyId,
                    CreatedAtUtc = DateTime.UtcNow,
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                });

                await setupContext.SaveChangesAsync();
            }

            RefreshTokenService.RefreshResult result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RotateRefreshTokenAsync(plainToken);
            }

            Assert.True(result.Success);
            Assert.NotNull(result.RefreshToken);
            Assert.NotNull(result.PlainTextToken);
            Assert.NotNull(result.User);

            Assert.Equal(userId, result.User.Id);
            Assert.Equal(familyId, result.RefreshToken.FamilyId);

            Assert.Equal(
                RefreshTokenService.HashToken(result.PlainTextToken),
                result.RefreshToken.TokenHash);

            await using (var verificationContext = new NeuroundStoreDbContext(options))
            {
                var oldToken = await verificationContext.RefreshTokens
                    .SingleAsync(token => token.TokenHash == tokenHash);

                var newToken = await verificationContext.RefreshTokens
                    .SingleAsync(token => token.Id == result.RefreshToken.Id);

                Assert.NotNull(oldToken.RevokedAtUtc);
                Assert.Equal(newToken.Id, oldToken.ReplacedByTokenId);
                Assert.Null(newToken.RevokedAtUtc);
                Assert.Equal(familyId, newToken.FamilyId);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_WithUnknownToken_ReturnsFailure()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var unknownToken = "unknown-refresh-token";

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();
            }

            RefreshTokenService.RefreshResult result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RotateRefreshTokenAsync(unknownToken);
            }

            Assert.False(result.Success);
            Assert.Null(result.RefreshToken);
            Assert.Null(result.PlainTextToken);
            Assert.Null(result.User);

            await using var verificationContext =
                new NeuroundStoreDbContext(options);

            var storedToken = await verificationContext.RefreshTokens
                .SingleOrDefaultAsync(token =>
                    token.TokenHash == RefreshTokenService.HashToken(unknownToken));

            Assert.Null(storedToken);
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_WithExpiredToken_ReturnsFailure()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();

        var plainToken = "expired-refresh-token";
        var tokenHash = RefreshTokenService.HashToken(plainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.Add(new RefreshToken
                {
                    UserId = userId,
                    TokenHash = tokenHash,
                    FamilyId = familyId,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-8),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1)
                });

                await setupContext.SaveChangesAsync();
            }

            RefreshTokenService.RefreshResult result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RotateRefreshTokenAsync(plainToken);
            }

            Assert.False(result.Success);
            Assert.Null(result.RefreshToken);
            Assert.Null(result.PlainTextToken);
            Assert.Null(result.User);

            await using (var verificationContext =
                         new NeuroundStoreDbContext(options))
            {
                var storedToken = await verificationContext.RefreshTokens
                    .SingleAsync(token => token.TokenHash == tokenHash);

                Assert.Null(storedToken.RevokedAtUtc);
                Assert.Null(storedToken.ReplacedByTokenId);

                var userTokenCount = await verificationContext.RefreshTokens
                    .CountAsync(token => token.UserId == userId);

                Assert.Equal(1, userTokenCount);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_WithReusedRotatedToken_RevokesItsFamilyOnly()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();

        var familyId = Guid.NewGuid();
        var otherFamilyId = Guid.NewGuid();

        var originalPlainToken = "reuse-detection-original-token";
        var originalTokenHash =
            RefreshTokenService.HashToken(originalPlainToken);

        var sameFamilyAdditionalPlainToken =
            "reuse-detection-additional-token";
        var sameFamilyAdditionalTokenHash =
            RefreshTokenService.HashToken(sameFamilyAdditionalPlainToken);

        var otherFamilyPlainToken =
            "reuse-detection-other-family-token";
        var otherFamilyTokenHash =
            RefreshTokenService.HashToken(otherFamilyPlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = originalTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = otherFamilyTokenHash,
                        FamilyId = otherFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            RefreshTokenService.RefreshResult rotationResult;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                rotationResult = await service.RotateRefreshTokenAsync(
                    originalPlainToken);
            }

            Assert.True(rotationResult.Success);
            Assert.NotNull(rotationResult.RefreshToken);
            Assert.NotNull(rotationResult.PlainTextToken);

            var rotatedTokenId = rotationResult.RefreshToken.Id;

            await using (var additionalTokenContext =
                         new NeuroundStoreDbContext(options))
            {
                additionalTokenContext.RefreshTokens.Add(new RefreshToken
                {
                    UserId = userId,
                    TokenHash = sameFamilyAdditionalTokenHash,
                    FamilyId = familyId,
                    CreatedAtUtc = DateTime.UtcNow,
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                });

                await additionalTokenContext.SaveChangesAsync();
            }

            RefreshTokenService.RefreshResult reuseResult;

            await using (var reuseContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(reuseContext);

                reuseResult = await service.RotateRefreshTokenAsync(
                    originalPlainToken);
            }

            Assert.False(reuseResult.Success);
            Assert.Null(reuseResult.RefreshToken);
            Assert.Null(reuseResult.PlainTextToken);
            Assert.Null(reuseResult.User);

            await using (var verificationContext =
                         new NeuroundStoreDbContext(options))
            {
                var familyTokens = await verificationContext.RefreshTokens
                    .Where(token => token.FamilyId == familyId)
                    .ToListAsync();

                Assert.Equal(3, familyTokens.Count);

                Assert.All(
                    familyTokens,
                    token => Assert.NotNull(token.RevokedAtUtc));

                var rotatedToken = familyTokens.Single(
                    token => token.Id == rotatedTokenId);

                Assert.NotNull(rotatedToken.RevokedAtUtc);

                var additionalToken = familyTokens.Single(
                    token => token.TokenHash == sameFamilyAdditionalTokenHash);

                Assert.NotNull(additionalToken.RevokedAtUtc);

                var otherFamilyToken = await verificationContext.RefreshTokens
                    .SingleAsync(token =>
                        token.TokenHash == otherFamilyTokenHash);

                Assert.Equal(otherFamilyId, otherFamilyToken.FamilyId);
                Assert.Null(otherFamilyToken.RevokedAtUtc);
                Assert.Null(otherFamilyToken.ReplacedByTokenId);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }


    [Fact]
    public async Task RotateRefreshTokenAsync_WithMultipleFamilies_RotatesOnlyRequestedFamily()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();

        var firstFamilyId = Guid.NewGuid();
        var secondFamilyId = Guid.NewGuid();

        var firstPlainToken = "first-family-refresh-token";
        var firstTokenHash =
            RefreshTokenService.HashToken(firstPlainToken);

        var secondPlainToken = "second-family-refresh-token";
        var secondTokenHash =
            RefreshTokenService.HashToken(secondPlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = firstTokenHash,
                        FamilyId = firstFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = secondTokenHash,
                        FamilyId = secondFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            RefreshTokenService.RefreshResult result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RotateRefreshTokenAsync(firstPlainToken);
            }

            Assert.True(result.Success);
            Assert.NotNull(result.RefreshToken);
            Assert.NotNull(result.PlainTextToken);
            Assert.Equal(firstFamilyId, result.RefreshToken.FamilyId);

            await using (var verificationContext =
                        new NeuroundStoreDbContext(options))
            {
                var firstFamilyTokens = await verificationContext.RefreshTokens
                    .Where(token => token.FamilyId == firstFamilyId)
                    .ToListAsync();

                Assert.Equal(2, firstFamilyTokens.Count);

                var oldFirstToken = firstFamilyTokens.Single(
                    token => token.TokenHash == firstTokenHash);

                var newFirstToken = firstFamilyTokens.Single(
                    token => token.Id == result.RefreshToken.Id);

                Assert.NotNull(oldFirstToken.RevokedAtUtc);
                Assert.Equal(newFirstToken.Id, oldFirstToken.ReplacedByTokenId);
                Assert.Null(newFirstToken.RevokedAtUtc);

                var secondFamilyToken =
                    await verificationContext.RefreshTokens
                        .SingleAsync(token =>
                            token.TokenHash == secondTokenHash);

                Assert.Equal(secondFamilyId, secondFamilyToken.FamilyId);
                Assert.Null(secondFamilyToken.RevokedAtUtc);
                Assert.Null(secondFamilyToken.ReplacedByTokenId);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_WithRevokedTokenWithoutReplacement_ReturnsFailureWithoutRevokingFamily()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();

        var familyId = Guid.NewGuid();
        var otherFamilyId = Guid.NewGuid();

        var revokedPlainToken = "revoked-without-replacement-token";
        var revokedTokenHash =
            RefreshTokenService.HashToken(revokedPlainToken);

        var activeSameFamilyPlainToken =
            "active-same-family-token";
        var activeSameFamilyTokenHash =
            RefreshTokenService.HashToken(activeSameFamilyPlainToken);

        var otherFamilyPlainToken =
            "active-other-family-token";
        var otherFamilyTokenHash =
            RefreshTokenService.HashToken(otherFamilyPlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = revokedTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow.AddMinutes(-5),
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
                        RevokedAtUtc = DateTime.UtcNow.AddMinutes(-1),
                        ReplacedByTokenId = null
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = activeSameFamilyTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = otherFamilyTokenHash,
                        FamilyId = otherFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            RefreshTokenService.RefreshResult result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RotateRefreshTokenAsync(
                    revokedPlainToken);
            }

            Assert.False(result.Success);
            Assert.Null(result.RefreshToken);
            Assert.Null(result.PlainTextToken);
            Assert.Null(result.User);

            await using (var verificationContext =
                         new NeuroundStoreDbContext(options))
            {
                var revokedToken = await verificationContext.RefreshTokens
                    .SingleAsync(token =>
                        token.TokenHash == revokedTokenHash);

                Assert.NotNull(revokedToken.RevokedAtUtc);
                Assert.Null(revokedToken.ReplacedByTokenId);

                var activeSameFamilyToken =
                    await verificationContext.RefreshTokens
                        .SingleAsync(token =>
                            token.TokenHash == activeSameFamilyTokenHash);

                Assert.Equal(familyId, activeSameFamilyToken.FamilyId);
                Assert.Null(activeSameFamilyToken.RevokedAtUtc);
                Assert.Null(activeSameFamilyToken.ReplacedByTokenId);

                var otherFamilyToken =
                    await verificationContext.RefreshTokens
                        .SingleAsync(token =>
                            token.TokenHash == otherFamilyTokenHash);

                Assert.Equal(otherFamilyId, otherFamilyToken.FamilyId);
                Assert.Null(otherFamilyToken.RevokedAtUtc);
                Assert.Null(otherFamilyToken.ReplacedByTokenId);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RotateRefreshTokenAsync_WithConcurrentRequestsUsingSameToken_OnlyOneSucceedsAndRevokesFamily()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();

        var plainToken = "concurrent-refresh-token";
        var tokenHash = RefreshTokenService.HashToken(plainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.Add(new RefreshToken
                {
                    UserId = userId,
                    TokenHash = tokenHash,
                    FamilyId = familyId,
                    CreatedAtUtc = DateTime.UtcNow,
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                });

                await setupContext.SaveChangesAsync();
            }

            var readyCount = 0;

            var allRequestsReady =
                new TaskCompletionSource(
                    TaskCreationOptions.RunContinuationsAsynchronously);

            var startRequests =
                new TaskCompletionSource(
                    TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<RefreshTokenService.RefreshResult> ExecuteRefreshAsync()
            {
                await using var serviceContext =
                    new NeuroundStoreDbContext(options);

                var service = new RefreshTokenService(serviceContext);

                if (Interlocked.Increment(ref readyCount) == 2)
                {
                    allRequestsReady.SetResult();
                }

                await startRequests.Task;

                return await service.RotateRefreshTokenAsync(plainToken);
            }

            var firstRequest = ExecuteRefreshAsync();
            var secondRequest = ExecuteRefreshAsync();

            await allRequestsReady.Task;

            startRequests.SetResult();

            var results = await Task.WhenAll(
                firstRequest,
                secondRequest);

            Assert.Single(results, result => result.Success);
            Assert.Single(results, result => !result.Success);

            var successfulResult = results.Single(result => result.Success);
            var failedResult = results.Single(result => !result.Success);

            Assert.NotNull(successfulResult.RefreshToken);
            Assert.NotNull(successfulResult.PlainTextToken);
            Assert.NotNull(successfulResult.User);

            Assert.Null(failedResult.RefreshToken);
            Assert.Null(failedResult.PlainTextToken);
            Assert.Null(failedResult.User);

            await using (var verificationContext =
                        new NeuroundStoreDbContext(options))
            {
                var familyTokens = await verificationContext.RefreshTokens
                    .Where(token => token.FamilyId == familyId)
                    .ToListAsync();

                Assert.Equal(2, familyTokens.Count);

                Assert.All(
                    familyTokens,
                    token => Assert.NotNull(token.RevokedAtUtc));

                var originalToken = familyTokens.Single(
                    token => token.TokenHash == tokenHash);

                Assert.Equal(
                    successfulResult.RefreshToken.Id,
                    originalToken.ReplacedByTokenId);

                var rotatedToken = familyTokens.Single(
                    token => token.Id == successfulResult.RefreshToken.Id);

                Assert.NotNull(rotatedToken.RevokedAtUtc);
                Assert.Null(rotatedToken.ReplacedByTokenId);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }


    [Fact]
    public async Task ChangePasswordAsync_WithValidPassword_RevokesAllUserRefreshTokenFamiliesOnly()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var firstFamilyId = Guid.NewGuid();
        var secondFamilyId = Guid.NewGuid();

        var currentPassword = "Current-password-123!";
        var newPassword = "New-password-456!";

        var userHasher = new PasswordHasher<UserAccount>();

        var user = CreateTestUser(userId);
        user.PasswordHash = userHasher.HashPassword(user, currentPassword);

        var otherUser = CreateTestUser(otherUserId);
        otherUser.PasswordHash = userHasher.HashPassword(
            otherUser,
            currentPassword);

        var firstFamilyTokenHash =
            RefreshTokenService.HashToken("password-change-family-one-token");

        var secondFamilyTokenHash =
            RefreshTokenService.HashToken("password-change-family-two-token");

        var otherUserTokenHash =
            RefreshTokenService.HashToken("password-change-other-user-token");

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.AddRange(user, otherUser);

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = firstFamilyTokenHash,
                        FamilyId = firstFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = secondFamilyTokenHash,
                        FamilyId = secondFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = otherUserId,
                        TokenHash = otherUserTokenHash,
                        FamilyId = Guid.NewGuid(),
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            ChangePasswordResult result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new AccountManagementService(
                    serviceContext,
                    new PasswordHasher<UserAccount>());

                result = await service.ChangePasswordAsync(
                    userId,
                    new ChangePasswordRequest
                    {
                        CurrentPassword = currentPassword,
                        NewPassword = newPassword
                    },
                    CancellationToken.None);
            }

            Assert.Equal(ChangePasswordResult.Success, result);

            await using (var verificationContext =
                        new NeuroundStoreDbContext(options))
            {
                var changedUser = await verificationContext.UserAccounts
                    .SingleAsync(item => item.Id == userId);

                Assert.Equal(
                    PasswordVerificationResult.Success,
                    userHasher.VerifyHashedPassword(
                        changedUser,
                        changedUser.PasswordHash,
                        newPassword));

                var userTokens = await verificationContext.RefreshTokens
                    .Where(token => token.UserId == userId)
                    .ToListAsync();

                Assert.Equal(2, userTokens.Count);

                Assert.All(
                    userTokens,
                    token => Assert.NotNull(token.RevokedAtUtc));

                Assert.Contains(
                    userTokens,
                    token => token.FamilyId == firstFamilyId);

                Assert.Contains(
                    userTokens,
                    token => token.FamilyId == secondFamilyId);

                var otherUserToken =
                    await verificationContext.RefreshTokens
                        .SingleAsync(token =>
                            token.TokenHash == otherUserTokenHash);

                Assert.Equal(otherUserId, otherUserToken.UserId);
                Assert.Null(otherUserToken.RevokedAtUtc);
                Assert.Null(otherUserToken.ReplacedByTokenId);
            }
        }
        finally
        {
            await CleanupAsync(options, userId);
            await CleanupAsync(options, otherUserId);
        }
    }


    [Fact]
    public async Task RevokeFamilyAsync_WithValidToken_RevokesAllFamilyTokens()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();

        var firstPlainToken = "logout-family-first-token";
        var secondPlainToken = "logout-family-second-token";

        var firstTokenHash = RefreshTokenService.HashToken(firstPlainToken);
        var secondTokenHash = RefreshTokenService.HashToken(secondPlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = firstTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = secondTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            bool result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RevokeFamilyAsync(firstPlainToken);
            }

            Assert.True(result);

            await using var verificationContext =
                new NeuroundStoreDbContext(options);

            var familyTokens = await verificationContext.RefreshTokens
                .Where(token => token.FamilyId == familyId)
                .ToListAsync();

            Assert.Equal(2, familyTokens.Count);

            Assert.All(
                familyTokens,
                token => Assert.NotNull(token.RevokedAtUtc));
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RevokeFamilyAsync_WithMultipleFamilies_RevokesOnlyRequestedFamily()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();

        var firstFamilyId = Guid.NewGuid();
        var secondFamilyId = Guid.NewGuid();

        var firstPlainToken = "logout-first-family-token";
        var secondPlainToken = "logout-second-family-token";

        var firstTokenHash = RefreshTokenService.HashToken(firstPlainToken);
        var secondTokenHash = RefreshTokenService.HashToken(secondPlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = firstTokenHash,
                        FamilyId = firstFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = secondTokenHash,
                        FamilyId = secondFamilyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            bool result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RevokeFamilyAsync(firstPlainToken);
            }

            Assert.True(result);

            await using var verificationContext =
                new NeuroundStoreDbContext(options);

            var firstFamilyToken = await verificationContext.RefreshTokens
                .SingleAsync(token => token.TokenHash == firstTokenHash);

            var secondFamilyToken = await verificationContext.RefreshTokens
                .SingleAsync(token => token.TokenHash == secondTokenHash);

            Assert.NotNull(firstFamilyToken.RevokedAtUtc);

            Assert.Equal(secondFamilyId, secondFamilyToken.FamilyId);
            Assert.Null(secondFamilyToken.RevokedAtUtc);
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RevokeFamilyAsync_WithUnknownToken_ReturnsFalseWithoutChanges()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();

        var storedPlainToken = "logout-stored-family-token";
        var unknownPlainToken = "logout-unknown-family-token";

        var storedTokenHash = RefreshTokenService.HashToken(storedPlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.Add(new RefreshToken
                {
                    UserId = userId,
                    TokenHash = storedTokenHash,
                    FamilyId = familyId,
                    CreatedAtUtc = DateTime.UtcNow,
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                });

                await setupContext.SaveChangesAsync();
            }

            bool result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RevokeFamilyAsync(unknownPlainToken);
            }

            Assert.False(result);

            await using var verificationContext =
                new NeuroundStoreDbContext(options);

            var storedToken = await verificationContext.RefreshTokens
                .SingleAsync(token => token.TokenHash == storedTokenHash);

            Assert.Null(storedToken.RevokedAtUtc);
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }

    [Fact]
    public async Task RevokeFamilyAsync_WithExpiredToken_RevokesItsFamily()
    {
        var options = CreateDbContextOptions();

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();

        var expiredPlainToken = "logout-expired-family-token";
        var activePlainToken = "logout-active-family-token";

        var expiredTokenHash = RefreshTokenService.HashToken(expiredPlainToken);
        var activeTokenHash = RefreshTokenService.HashToken(activePlainToken);

        try
        {
            await using (var setupContext = new NeuroundStoreDbContext(options))
            {
                await setupContext.Database.MigrateAsync();

                setupContext.UserAccounts.Add(CreateTestUser(userId));

                setupContext.RefreshTokens.AddRange(
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = expiredTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow.AddDays(-8),
                        ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1)
                    },
                    new RefreshToken
                    {
                        UserId = userId,
                        TokenHash = activeTokenHash,
                        FamilyId = familyId,
                        CreatedAtUtc = DateTime.UtcNow,
                        ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
                    });

                await setupContext.SaveChangesAsync();
            }

            bool result;

            await using (var serviceContext = new NeuroundStoreDbContext(options))
            {
                var service = new RefreshTokenService(serviceContext);

                result = await service.RevokeFamilyAsync(expiredPlainToken);
            }

            Assert.True(result);

            await using var verificationContext =
                new NeuroundStoreDbContext(options);

            var familyTokens = await verificationContext.RefreshTokens
                .Where(token => token.FamilyId == familyId)
                .ToListAsync();

            Assert.Equal(2, familyTokens.Count);

            Assert.All(
                familyTokens,
                token => Assert.NotNull(token.RevokedAtUtc));
        }
        finally
        {
            await CleanupAsync(options, userId);
        }
    }


    private static UserAccount CreateTestUser(Guid userId)
    {
        return new UserAccount
        {
            Id = userId,
            Email = $"{userId}@example.com",
            NormalizedEmail = $"{userId}@EXAMPLE.COM",
            UserName = $"user_{userId:N}",
            NormalizedUserName = $"USER_{userId:N}",
            PasswordHash = "test-password-hash",
            IsEmailVerified = true
        };
    }

    private static DbContextOptions<NeuroundStoreDbContext>
        CreateDbContextOptions()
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

        using var context = new NeuroundStoreDbContext(options);

        var databaseName = context.Database.GetDbConnection().Database;

        Assert.Equal("NeuroundStore_Tests", databaseName);

        return options;
    }

    private static async Task CleanupAsync(
        DbContextOptions<NeuroundStoreDbContext> options,
        Guid userId)
    {
        await using var context = new NeuroundStoreDbContext(options);

        var tokens = await context.RefreshTokens
            .Where(token => token.UserId == userId)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.ReplacedByTokenId = null;
        }

        await context.SaveChangesAsync();

        context.RefreshTokens.RemoveRange(tokens);

        var user = await context.UserAccounts
            .SingleOrDefaultAsync(item => item.Id == userId);

        if (user is not null)
        {
            context.UserAccounts.Remove(user);
        }

        await context.SaveChangesAsync();
    }
}


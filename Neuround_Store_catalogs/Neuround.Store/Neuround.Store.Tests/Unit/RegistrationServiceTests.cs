using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Neuround.Store.Tests.Unit;

public class RegistrationServiceTests
{
    private static (
        NeuroundStoreDbContext DbContext,
        RegistrationService Service,
        PasswordHasher<UserAccount> Hasher
    ) CreateService()
    {
        var options = new DbContextOptionsBuilder<NeuroundStoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var dbContext = new NeuroundStoreDbContext(options);
        var hasher = new PasswordHasher<UserAccount>();

        var service = new RegistrationService(dbContext, hasher);

        return (dbContext, service, hasher);
    }

    private static RegisterRequest CreateRequest(
        string email = "player@example.com",
        string userName = "Player_123",
        string password = "StrongPassword123")
    {
        return new RegisterRequest
        {
            Email = email,
            UserName = userName,
            Password = password
        };
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_CreatesUser()
    {
        var (db, service, _) = CreateService();

        try
        {
            var request = CreateRequest();

            var response = await service.RegisterAsync(request);

            var user = await db.UserAccounts
                .SingleAsync();

            Assert.NotEqual(Guid.Empty, response.UserId);
            Assert.Equal("player@example.com", response.Email);
            Assert.Equal("Player_123", response.UserName);
            Assert.False(response.IsEmailVerified);

            Assert.Equal(response.UserId, user.Id);
            Assert.Equal("PLAYER@EXAMPLE.COM", user.NormalizedEmail);
            Assert.Equal("PLAYER_123", user.NormalizedUserName);
            Assert.False(user.IsEmailVerified);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task RegisterAsync_HashesPassword()
    {
        var (db, service, hasher) = CreateService();

        try
        {
            const string password = "StrongPassword123";

            await service.RegisterAsync(CreateRequest(password: password));

            var user = await db.UserAccounts.SingleAsync();

            Assert.NotEqual(password, user.PasswordHash);

            var verificationResult = hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password);

            Assert.Equal(
                PasswordVerificationResult.Success,
                verificationResult);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsConflict()
    {
        var (db, service, _) = CreateService();

        try
        {
            await service.RegisterAsync(CreateRequest());

            var duplicateRequest = CreateRequest(
                email: "PLAYER@example.com",
                userName: "AnotherPlayer");

            await Assert.ThrowsAsync<RegistrationConflictException>(
                () => service.RegisterAsync(duplicateRequest));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task RegisterAsync_WithExistingUserName_ThrowsConflict()
    {
        var (db, service, _) = CreateService();

        try
        {
            await service.RegisterAsync(CreateRequest());

            var duplicateRequest = CreateRequest(
                email: "another@example.com",
                userName: "player_123");

            await Assert.ThrowsAsync<RegistrationConflictException>(
                () => service.RegisterAsync(duplicateRequest));
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task RegisterAsync_WithDifferentData_CreatesTwoUsers()
    {
        var (db, service, _) = CreateService();

        try
        {
            await service.RegisterAsync(CreateRequest());

            await service.RegisterAsync(
                CreateRequest(
                    email: "another@example.com",
                    userName: "Another_123"));

            var userCount = await db.UserAccounts.CountAsync();

            Assert.Equal(2, userCount);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }
}
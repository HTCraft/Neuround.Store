using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;

namespace Neuround.Store.Tests.Integration;

public class AuthControllerTests
{
    private static async Task<UserAccount> CreateUserAsync(
        NeuroundStoreWebApplicationFactory factory,
        string email,
        string password,
        bool isEmailVerified = true)
    {
        await using var scope = factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        var userName = $"Locked{Guid.NewGuid():N}";

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            IsEmailVerified = isEmailVerified,
            CreatedAtUtc = DateTime.UtcNow
        };

        var passwordHasher = new PasswordHasher<UserAccount>();

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            password);

        dbContext.UserAccounts.Add(user);

        await dbContext.SaveChangesAsync();

        return user;
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOk()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        
        string email = $"{Guid.NewGuid():N}@example.com";
        const string password = "ValidPassword123!";

        var user = await CreateUserAsync(
            factory,
            email,
            password);

        var request = new LoginRequest
        {
            Email = email,
            Password = password
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal("Bearer", result.TokenType);
        Assert.NotEqual(default, result.ExpiresAtUtc);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.AccessToken);

        Assert.Equal(
            NeuroundStoreWebApplicationFactory.TestIssuer,
            jwt.Issuer);

        Assert.Contains(
            NeuroundStoreWebApplicationFactory.TestAudience,
            jwt.Audiences);

        Assert.Equal(
            user.Id.ToString(),
            jwt.Subject);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        const string correctPassword = "ValidPassword123!";

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"wrong-password-{uniqueId}@example.com";

        await CreateUserAsync(
            factory,
            email,
            correctPassword);

        var request = new LoginRequest
        {
            Email = email,
            Password = "WrongPassword123!"
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnverifiedEmail_ReturnsForbidden()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        const string password = "ValidPassword123!";
        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"unverified-{uniqueId}@example.com";

        await CreateUserAsync(
            factory,
            email,
            password,
            isEmailVerified: false);

        var request = new LoginRequest
        {
            Email = email,
            Password = password
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "ValidPassword123!"
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithEmptyEmailAndPassword_ReturnsBadRequest()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new LoginRequest
        {
            Email = string.Empty,
            Password = string.Empty
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidEmailFormat_ReturnsBadRequest()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new LoginRequest
        {
            Email = "invalid-email",
            Password = "ValidPassword123!"
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithPasswordExceedingMaximumLength_ReturnsBadRequest()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new LoginRequest
        {
            Email = "long-password@example.com",
            Password = new string('A', 129)
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_WithMaximumLengthPassword_ReturnsOk()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"max-password-{uniqueId}@example.com";
        var password = new string('A', 128);

        await CreateUserAsync(
            factory,
            email,
            password);

        var request = new LoginRequest
        {
            Email = email,
            Password = password
        };

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task ResendCode_WithUnverifiedUser_ReturnsAccepted()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"resend-code-{uniqueId}@example.com";

        var user = await CreateUserAsync(
            factory,
            email,
            "ValidPassword123!",
            isEmailVerified: false);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            new ResendVerificationCodeRequest
            {
                UserId = user.Id
            });

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);
    }

    [Fact]
    public async Task ResendCode_WithUnknownUser_ReturnsAccepted()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            new ResendVerificationCodeRequest
            {
                UserId = Guid.NewGuid()
            });

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);
    }

    [Fact]
    public async Task ResendCode_WithVerifiedUser_ReturnsAccepted()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"verified-resend-{uniqueId}@example.com";   

        var user = await CreateUserAsync(
            factory,
            email,
            "ValidPassword123!",
            isEmailVerified: true);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            new ResendVerificationCodeRequest
            {
                UserId = user.Id
            });

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);
    }

    [Fact]
    public async Task ResendCode_WithEmptyUserId_ReturnsBadRequest()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            new ResendVerificationCodeRequest
            {
                UserId = Guid.Empty
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task ResendCode_WhenEmailDeliveryFails_ReturnsServiceUnavailable()
    {
        using var factory = new NeuroundStoreWebApplicationFactory(
            emailSenderShouldFail: true);

        using var client = factory.CreateClient();

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"resend-{uniqueId}@example.com";

        var user = await CreateUserAsync(
            factory,
            email,
            "ValidPassword123!",
            isEmailVerified: false);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            new ResendVerificationCodeRequest
            {
                UserId = user.Id
            });

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);
    }

    [Fact]
    public async Task ResendCode_WithinCooldown_ReturnsAccepted()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var user = await CreateUserAsync(
            factory,
            $"resend-cooldown-{Guid.NewGuid():N}@example.com",
            "ValidPassword123!",
            isEmailVerified: false);

        var request = new ResendVerificationCodeRequest
        {
            UserId = user.Id
        };

        var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            request);

        var secondResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            request);

        Assert.Equal(
            HttpStatusCode.Accepted,
            firstResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.Accepted,
            secondResponse.StatusCode);

        Assert.Equal(1, factory.SentEmailCount);
    }

    [Fact]
    public async Task Login_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "ValidPassword123!"
        };

        for (var i = 0; i < 5; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                request);

            Assert.True(
                response.StatusCode == HttpStatusCode.Unauthorized,
                $"Запрос №{i + 1}: ожидался Unauthorized, получен {response.StatusCode}.");
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            request);

        Assert.Equal(
        HttpStatusCode.TooManyRequests,
        limitedResponse.StatusCode);

        var retryAfter = limitedResponse.Headers.RetryAfter;

        Assert.NotNull(retryAfter);
        Assert.NotNull(retryAfter.Delta);

        Assert.True(
            retryAfter.Delta.Value > TimeSpan.Zero,
            "Retry-After должен указывать положительное время ожидания.");
    }

    [Fact]
    public async Task ResendCode_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new ResendVerificationCodeRequest
        {
            UserId = Guid.NewGuid()
        };

        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/v1/auth/resend-code",
                request);

            Assert.Equal(
                HttpStatusCode.Accepted,
                response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/resend-code",
            request);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);

        var retryAfter = limitedResponse.Headers.RetryAfter;

        Assert.NotNull(retryAfter);
        Assert.NotNull(retryAfter.Delta);

        Assert.True(
            retryAfter.Delta.Value > TimeSpan.Zero,
            "Retry-After должен указывать положительное время ожидания.");
    }

    [Fact]
    public async Task Register_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new { };

        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/v1/auth/register",
                request);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);

        var retryAfter = limitedResponse.Headers.RetryAfter;

        Assert.NotNull(retryAfter);
        Assert.NotNull(retryAfter.Delta);

        Assert.True(
            retryAfter.Delta.Value > TimeSpan.Zero,
            "Retry-After должен указывать положительное время ожидания.");
    }

    [Fact]
    public async Task Refresh_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new RefreshRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        for (var i = 0; i < 20; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/v1/auth/refresh",
                request);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            request);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);

        var retryAfter = limitedResponse.Headers.RetryAfter;

        Assert.NotNull(retryAfter);
        Assert.NotNull(retryAfter.Delta);

        Assert.True(
            retryAfter.Delta.Value > TimeSpan.Zero,
            "Retry-After должен указывать положительное время ожидания.");
    }

    [Fact]
    public async Task VerifyEmail_WhenRateLimitExceeded_ReturnsTooManyRequests()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new VerifyEmailRequest
        {
            UserId = Guid.NewGuid(),
            Code = "000000"
        };

        for (var i = 0; i < 5; i++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/v1/auth/verify-email",
                request);

            Assert.NotEqual(
                HttpStatusCode.TooManyRequests,
                response.StatusCode);
        }

        var limitedResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/verify-email",
            request);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);

        var retryAfter = limitedResponse.Headers.RetryAfter;

        Assert.NotNull(retryAfter);
        Assert.NotNull(retryAfter.Delta);

        Assert.True(
            retryAfter.Delta.Value > TimeSpan.Zero,
            "Retry-After должен указывать положительное время ожидания.");
    }


    [Fact]
    public async Task Refresh_WithValidToken_RotatesTokenSuccessfully()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        const string password = "ValidPassword123!";

        var email = $"refresh-rotation-{Guid.NewGuid():N}@example.com";

        await CreateUserAsync(
            factory,
            email,
            password);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginResult = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResult);
        Assert.False(string.IsNullOrWhiteSpace(loginResult.RefreshToken));

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken
            });

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var refreshResult = await refreshResponse.Content
            .ReadFromJsonAsync<RefreshResponse>();

        Assert.NotNull(refreshResult);
        Assert.False(string.IsNullOrWhiteSpace(refreshResult.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshResult.RefreshToken));
        Assert.Equal("Bearer", refreshResult.TokenType);

        Assert.NotEqual(
            loginResult.RefreshToken,
            refreshResult.RefreshToken);

        var oldTokenResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldTokenResponse.StatusCode);
    }


    [Fact]
    public async Task Refresh_WhenOldTokenIsReused_RevokesTokenFamily()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        const string password = "ValidPassword123!";
        var email = $"refresh-reuse-{Guid.NewGuid():N}@example.com";

        await CreateUserAsync(factory, email, password);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginResult = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResult);

        var firstRefreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken
            });

        Assert.Equal(HttpStatusCode.OK, firstRefreshResponse.StatusCode);

        var firstRefreshResult = await firstRefreshResponse.Content
            .ReadFromJsonAsync<RefreshResponse>();

        Assert.NotNull(firstRefreshResult);

        var reuseResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            reuseResponse.StatusCode);

        var familyTokenResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = firstRefreshResult.RefreshToken
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            familyTokenResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_WhenMultipleSessionsExist_RevokesOnlyCurrentSession()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        const string password = "ValidPassword123!";
        var email = $"multiple-sessions-{Guid.NewGuid():N}@example.com";

        await CreateUserAsync(factory, email, password);

        var firstLoginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, firstLoginResponse.StatusCode);

        var firstLoginResult = await firstLoginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(firstLoginResult);

        var secondLoginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, secondLoginResponse.StatusCode);

        var secondLoginResult = await secondLoginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(secondLoginResult);

        Assert.NotEqual(
            firstLoginResult.RefreshToken,
            secondLoginResult.RefreshToken);

        var logoutResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/logout",
            new RefreshRequest
            {
                RefreshToken = firstLoginResult.RefreshToken
            });

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        var firstSessionRefreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = firstLoginResult.RefreshToken
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            firstSessionRefreshResponse.StatusCode);

        var secondSessionRefreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = secondLoginResult.RefreshToken
            });

        Assert.Equal(
            HttpStatusCode.OK,
            secondSessionRefreshResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_WithValidRefreshToken_ReturnsOkAndRevokesToken()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        const string password = "ValidPassword123!";

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"logout-{uniqueId}@example.com";
        var userName = $"Unverified{uniqueId}";


        await CreateUserAsync(factory, email, password);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginResult = await loginResponse.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResult);
        Assert.False(string.IsNullOrWhiteSpace(loginResult.RefreshToken));

        var logoutResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/logout",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken
            });

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshRequest
            {
                RefreshToken = loginResult.RefreshToken
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            refreshResponse.StatusCode);
    }
}

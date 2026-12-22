using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Neuround.Store.Api.Contracts;
using System.Text.Json;

namespace Neuround.Store.Tests;

public class AccountControllerTests
{
    [Fact]
    public async Task GetCurrentUser_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/api/v1/account/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WithInvalidSignature_ReturnsUnauthorized()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var invalidSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                "InvalidTestSigningKey0123456789ABC"));

        var token = CreateToken(
            NeuroundStoreWebApplicationFactory.TestIssuer,
            NeuroundStoreWebApplicationFactory.TestAudience,
            signingKey: invalidSigningKey);

        SetBearerToken(client, token);

        var response = await client.GetAsync(
            "/api/v1/account/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WithInvalidIssuer_ReturnsUnauthorized()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var token = CreateToken(
            "InvalidIssuer",
            NeuroundStoreWebApplicationFactory.TestAudience);

        SetBearerToken(client, token);

        var response = await client.GetAsync(
            "/api/v1/account/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WithInvalidAudience_ReturnsUnauthorized()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        var token = CreateToken(
            NeuroundStoreWebApplicationFactory.TestIssuer,
            "InvalidAudience");

        SetBearerToken(client, token);

        var response = await client.GetAsync(
            "/api/v1/account/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_WithValidTokenAndExistingUser_ReturnsOk()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();
        using var client = factory.CreateClient();

        string email = $"resend-cooldown-{Guid.NewGuid():N}@example.com";
        var uniqueId = Guid.NewGuid().ToString("N");
        string userName =  $"Unverified{uniqueId}";

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            PasswordHash = "TestPasswordHash",
            IsEmailVerified = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<NeuroundStoreDbContext>();

            dbContext.UserAccounts.Add(user);
            await dbContext.SaveChangesAsync();
        }

        var token = CreateToken(
            NeuroundStoreWebApplicationFactory.TestIssuer,
            NeuroundStoreWebApplicationFactory.TestAudience,
            user.Id);

        SetBearerToken(client, token);

        var response = await client.GetAsync(
            "/api/v1/account/me");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        await using var contentStream =
            await response.Content.ReadAsStreamAsync();

        var result = await JsonSerializer.DeserializeAsync<CurrentUserResponse>(
            contentStream,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));          

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(user.UserName, result.UserName);
        Assert.Equal(user.IsEmailVerified, result.IsEmailVerified);
        Assert.Null(result.LastLoginAtUtc);
        Assert.InRange(
            Math.Abs((user.CreatedAtUtc - result.CreatedAtUtc).Ticks),
            0L,
            10L);
    }

    [Fact]
public async Task GetCurrentUser_WithValidTokenAndMissingUser_ReturnsNotFound()
{
    using var factory = new NeuroundStoreWebApplicationFactory();
    using var client = factory.CreateClient();

    var token = CreateToken(
        NeuroundStoreWebApplicationFactory.TestIssuer,
        NeuroundStoreWebApplicationFactory.TestAudience,
        Guid.NewGuid());

    SetBearerToken(client, token);

    var response = await client.GetAsync(
        "/api/v1/account/me");

    Assert.Equal(
        HttpStatusCode.NotFound,
        response.StatusCode);
}
    private static string CreateToken(
        string issuer,
        string audience,
        Guid? userId = null,
        SecurityKey? signingKey = null)
    {
        var key = signingKey ?? new SymmetricSecurityKey(
            Convert.FromBase64String(
                NeuroundStoreWebApplicationFactory.TestSigningKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                (userId ?? Guid.NewGuid()).ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    private static void SetBearerToken(
        HttpClient client,
        string token)
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);
    }
}
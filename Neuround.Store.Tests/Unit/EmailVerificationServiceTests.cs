
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Configuration;
using Neuround.Store.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using System.Security.Cryptography;

namespace Neuround.Store.Tests.Unit;

public class EmailVerificationServiceTests
{
    [Fact]
    public async Task SendVerificationCodeAsync_SendsEmail()
    {
        await using var fixture = await TestFixture.CreateAsync();

        await fixture.Service.SendVerificationCodeAsync(
            fixture.User.Id,
            fixture.User.Email);

        Assert.Single(fixture.EmailSender.SentEmails);

        var email = fixture.EmailSender.SentEmails[0];

        Assert.Equal(fixture.User.Email, email.ToEmail);
        Assert.Contains("Neuround.Store", email.Subject);
        Assert.Contains("verification code", email.TextBody);
        Assert.NotNull(email.HtmlBody);
    }

    [Fact]
    public async Task SendVerificationCodeAsync_CreatesActiveCode()
    {
        await using var fixture = await TestFixture.CreateAsync();

        await fixture.Service.SendVerificationCodeAsync(
            fixture.User.Id,
            fixture.User.Email);

        var code = await fixture.DbContext.EmailVerificationCodes
            .SingleAsync(item =>
                item.UserAccountId == fixture.User.Id);

        Assert.Null(code.UsedAtUtc);
        Assert.True(code.ExpiresAtUtc > DateTime.UtcNow);
        Assert.Equal(0, code.Attempts);
        Assert.NotEqual(string.Empty, code.CodeHash);
    }

    [Fact]
    public async Task SendVerificationCodeAsync_WhenEmailFails_InvalidatesCode()
    {
        await using var fixture = await TestFixture.CreateAsync();

        fixture.EmailSender.ShouldFail = true;

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => fixture.Service.SendVerificationCodeAsync(
                fixture.User.Id,
                fixture.User.Email));

        var activeCodes = await fixture.DbContext.EmailVerificationCodes
            .Where(item =>
                item.UserAccountId == fixture.User.Id &&
                item.UsedAtUtc == null)
            .ToListAsync();

        Assert.Empty(activeCodes);
    }

    [Fact]
    public async Task ResendVerificationCodeAsync_SendsNewCode()
    {
        await using var fixture = await TestFixture.CreateAsync();

        await fixture.Service.SendVerificationCodeAsync(
            fixture.User.Id,
            fixture.User.Email);

        var firstCode = await fixture.DbContext.EmailVerificationCodes
            .SingleAsync();

        // Simulate that the 60-second cooldown has expired.
        firstCode.CreatedAtUtc = DateTime.UtcNow.AddSeconds(-61);

        await fixture.DbContext.SaveChangesAsync();

        await fixture.Service.ResendVerificationCodeAsync(
            fixture.User.Id);

        var codes = await fixture.DbContext.EmailVerificationCodes
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();

        Assert.Equal(2, codes.Count);
        Assert.NotNull(codes[0].UsedAtUtc);
        Assert.Null(codes[1].UsedAtUtc);

        Assert.Equal(2, fixture.EmailSender.SentEmails.Count);
        Assert.NotEqual(
            firstCode.CodeHash,
            codes[1].CodeHash);
    }

    [Fact]
    public async Task ResendVerificationCodeAsync_ForUnknownUser_DoesNotSendEmail()
    {
        await using var fixture = await TestFixture.CreateAsync();

        await fixture.Service.ResendVerificationCodeAsync(
            Guid.NewGuid());

        Assert.Empty(fixture.EmailSender.SentEmails);
    }

    [Fact]
    public async Task ResendVerificationCodeAsync_ForVerifiedUser_DoesNotSendEmail()
    {
        await using var fixture = await TestFixture.CreateAsync();

        fixture.User.IsEmailVerified = true;
        await fixture.DbContext.SaveChangesAsync();

        await fixture.Service.ResendVerificationCodeAsync(
            fixture.User.Id);

        Assert.Empty(fixture.EmailSender.SentEmails);
    }

    [Fact]
    public async Task ResendVerificationCodeAsync_AfterCooldownExpires_SendsNewCode()
    {
        await using var fixture = await TestFixture.CreateAsync();

        await fixture.Service.SendVerificationCodeAsync(
            fixture.User.Id,
            fixture.User.Email);

        var firstCode = await fixture.DbContext.EmailVerificationCodes
            .SingleAsync();

        // Simulate that exactly 60 seconds have passed.
        firstCode.CreatedAtUtc = DateTime.UtcNow.AddSeconds(-60);

        await fixture.DbContext.SaveChangesAsync();

        await fixture.Service.ResendVerificationCodeAsync(
            fixture.User.Id);

        Assert.Equal(2, fixture.EmailSender.SentEmails.Count);

        var codes = await fixture.DbContext.EmailVerificationCodes
            .OrderBy(item => item.CreatedAtUtc)
            .ToListAsync();

        Assert.Equal(2, codes.Count);
        Assert.NotNull(codes[0].UsedAtUtc);
        Assert.Null(codes[1].UsedAtUtc);
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        public NeuroundStoreDbContext DbContext { get; }
        public UserAccount User { get; }
        public FakeEmailSender EmailSender { get; }
        public EmailVerificationService Service { get; }

        private TestFixture(
            NeuroundStoreDbContext dbContext,
            UserAccount user,
            FakeEmailSender emailSender,
            EmailVerificationService service)
        {
            DbContext = dbContext;
            User = user;
            EmailSender = emailSender;
            Service = service;
        }

        public static async Task<TestFixture> CreateAsync()
        {
            var options = new DbContextOptionsBuilder<NeuroundStoreDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var dbContext = new NeuroundStoreDbContext(options);

            var user = new UserAccount
            {
                Id = Guid.NewGuid(),
                Email = "player@example.com",
                NormalizedEmail = "PLAYER@EXAMPLE.COM",
                UserName = "Player_123",
                NormalizedUserName = "PLAYER_123",
                PasswordHash = "test-password-hash",
                IsEmailVerified = false,
                CreatedAtUtc = DateTime.UtcNow
            };

            dbContext.UserAccounts.Add(user);
            await dbContext.SaveChangesAsync();

            var verificationOptions = Options.Create(
                new EmailVerificationOptions
                {
                    HmacKey = Convert.ToBase64String(
                        RandomNumberGenerator.GetBytes(32)),
                    CodeLifetimeMinutes = 30,
                    MaxAttempts = 5
                });

            var emailSender = new FakeEmailSender();

            var service = new EmailVerificationService(
                dbContext,
                verificationOptions,
                emailSender,
                NullLogger<EmailVerificationService>.Instance);

            return new TestFixture(
                dbContext,
                user,
                emailSender,
                service);
        }

        public async ValueTask DisposeAsync()
        {
            await DbContext.DisposeAsync();
        }
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public List<SentEmail> SentEmails { get; } = [];

        public bool ShouldFail { get; set; }

        public Task SendAsync(
            string toEmail,
            string subject,
            string textBody,
            string? htmlBody = null,
            CancellationToken cancellationToken = default)
        {
            if (ShouldFail)
            {
                throw new InvalidOperationException(
                    "Simulated SMTP failure.");
            }

            SentEmails.Add(new SentEmail(
                toEmail,
                subject,
                textBody,
                htmlBody));

            return Task.CompletedTask;
        }
    }

    private sealed record SentEmail(
        string ToEmail,
        string Subject,
        string TextBody,
        string? HtmlBody);
}

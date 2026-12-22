using System.Security.Cryptography;
using System.Text;
using Neuround.Store.Api.Configuration;
using Neuround.Store.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace Neuround.Store.Api.Services;

public class EmailVerificationService
{
    private readonly NeuroundStoreDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<EmailVerificationService> _logger;
    private readonly byte[] _hmacKey;
    private readonly int _codeLifetimeMinutes;
    private readonly int _maxAttempts;
    private const int ResendCooldownSeconds = 60;

    public EmailVerificationService(
        NeuroundStoreDbContext dbContext,
        IOptions<EmailVerificationOptions> options,
        IEmailSender emailSender,
        ILogger<EmailVerificationService> logger)
    {
        _dbContext = dbContext;
        _emailSender = emailSender;
        _logger = logger;

        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.HmacKey))
        {
            throw new InvalidOperationException(
                "Email verification HMAC key is not configured.");
        }

        try
        {
            _hmacKey = Convert.FromBase64String(settings.HmacKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Email verification HMAC key must be valid Base64.",
                exception);
        }

        if (_hmacKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Email verification HMAC key must contain at least 32 bytes.");
        }

        if (settings.CodeLifetimeMinutes <= 0)
        {
            throw new InvalidOperationException(
                "Email verification code lifetime must be positive.");
        }

        if (settings.MaxAttempts <= 0)
        {
            throw new InvalidOperationException(
                "Email verification maximum attempts must be positive.");
        }

        _codeLifetimeMinutes = settings.CodeLifetimeMinutes;
        _maxAttempts = settings.MaxAttempts;
    }

    public async Task<string> CreateCodeAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                account => account.Id == userId,
                cancellationToken);

        if (user is null)
        {
            throw new InvalidOperationException(
                "User account was not found.");
        }

        if (user.IsEmailVerified)
        {
            throw new InvalidOperationException(
                "Email address is already verified.");
        }

        var now = DateTime.UtcNow;

        // Invalidate all previous unused verification codes.
        var previousCodes = await _dbContext.EmailVerificationCodes
            .Where(code =>
                code.UserAccountId == userId &&
                code.UsedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var previousCode in previousCodes)
        {
            previousCode.UsedAtUtc = now;
        }

        // Generate a cryptographically secure six-digit code.
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000)
            .ToString("D6");

        var verificationCode = new Entities.EmailVerificationCode
        {
            UserAccountId = userId,
            CodeHash = CalculateCodeHash(userId, code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(_codeLifetimeMinutes),
            Attempts = 0
        };

        _dbContext.EmailVerificationCodes.Add(verificationCode);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // The plain code is returned only to the internal caller
        // so that the email delivery service can send it.
        return code;
    }

    public async Task<EmailVerificationResult> VerifyCodeAsync(
        Guid userId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                account => account.Id == userId,
                cancellationToken);

        if (user is null)
        {
            return EmailVerificationResult.UserNotFound;
        }

        if (user.IsEmailVerified)
        {
            return EmailVerificationResult.AlreadyVerified;
        }

        var verificationCode = await _dbContext.EmailVerificationCodes
            .Where(item =>
                item.UserAccountId == userId &&
                item.UsedAtUtc == null)
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (verificationCode is null)
        {
            return EmailVerificationResult.NoActiveCode;
        }

        var now = DateTime.UtcNow;

        if (verificationCode.ExpiresAtUtc <= now)
        {
            verificationCode.UsedAtUtc = now;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return EmailVerificationResult.Expired;
        }

        if (verificationCode.Attempts >= _maxAttempts)
        {
            verificationCode.UsedAtUtc = now;

            await _dbContext.SaveChangesAsync(cancellationToken);

            return EmailVerificationResult.AttemptsExceeded;
        }

        // Validate the submitted code format.
        if (string.IsNullOrWhiteSpace(code) ||
            code.Length != 6 ||
            code.Any(character => character is < '0' or > '9'))
        {
            verificationCode.Attempts++;

            if (verificationCode.Attempts >= _maxAttempts)
            {
                verificationCode.UsedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            return verificationCode.Attempts >= _maxAttempts
                ? EmailVerificationResult.AttemptsExceeded
                : EmailVerificationResult.InvalidCode;
        }

        var submittedHash = CalculateCodeHash(userId, code);

        var storedHashBytes =
            Convert.FromBase64String(verificationCode.CodeHash);

        var submittedHashBytes =
            Convert.FromBase64String(submittedHash);

        // Constant-time comparison helps prevent timing attacks.
        var isMatch = CryptographicOperations.FixedTimeEquals(
            storedHashBytes,
            submittedHashBytes);

        if (!isMatch)
        {
            verificationCode.Attempts++;

            if (verificationCode.Attempts >= _maxAttempts)
            {
                verificationCode.UsedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            return verificationCode.Attempts >= _maxAttempts
                ? EmailVerificationResult.AttemptsExceeded
                : EmailVerificationResult.InvalidCode;
        }

        // Verification successful.
        verificationCode.UsedAtUtc = now;
        user.IsEmailVerified = true;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return EmailVerificationResult.Success;
    }

    private string CalculateCodeHash(Guid userId, string code)
    {
        var value = $"{userId:N}:{code}";
        var valueBytes = Encoding.UTF8.GetBytes(value);

        var hashBytes = HMACSHA256.HashData(
            _hmacKey,
            valueBytes);

        return Convert.ToBase64String(hashBytes);
    }

    public async Task SendVerificationCodeAsync(
        Guid userId,
        string email,
        CancellationToken cancellationToken = default)
    {
        var code = await CreateCodeAsync(
            userId,
            cancellationToken);

        var subject = "Neuround.Store - Email verification";

        var textBody = $"""
            Welcome to Neuround.Store!

            Your email verification code is: {code}

            This code expires in {_codeLifetimeMinutes} minutes.

            If you did not create a Neuround.Store account, you can ignore this email.
            """;

        var htmlBody = $"""
            <!DOCTYPE html>
            <html>
            <body style="font-family: Arial, sans-serif; color: #333;">
                <h2>Welcome to Neuround.Store!</h2>
                <p>Use the following code to verify your email address:</p>
                <div style="font-size: 30px; font-weight: bold;
                            letter-spacing: 6px; padding: 15px 0;">
                    {code}
                </div>
                <p>This code expires in {_codeLifetimeMinutes} minutes.</p>
                <p>If you did not create a Neuround.Store account,
                you can ignore this email.</p>
            </body>
            </html>
            """;

        try
        {
            await _emailSender.SendAsync(
                email,
                subject,
                textBody,
                htmlBody,
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to send verification email for user {UserId}.",
                userId);

            // Invalidate the code that could not be delivered.
            var activeCodes = await _dbContext.EmailVerificationCodes
                .Where(item =>
                    item.UserAccountId == userId &&
                    item.UsedAtUtc == null)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;

            foreach (var activeCode in activeCodes)
            {
                activeCode.UsedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new EmailDeliveryException(
                "The verification email could not be sent.",
                exception);
        }
    }

    public async Task ResendVerificationCodeAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                account => account.Id == userId,
                cancellationToken);

        // Do not disclose whether an account exists or is already verified.
        if (user is null || user.IsEmailVerified)
        {
            return;
        }

        var now = DateTime.UtcNow;

        var latestActiveCode = await _dbContext.EmailVerificationCodes
            .Where(code =>
                code.UserAccountId == userId &&
                code.UsedAtUtc == null)
            .OrderByDescending(code => code.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestActiveCode is not null &&
            now - latestActiveCode.CreatedAtUtc <
            TimeSpan.FromSeconds(ResendCooldownSeconds))
        {
            return;
        }

        await SendVerificationCodeAsync(
            user.Id,
            user.Email,
            cancellationToken);
    }
}

public class EmailDeliveryException : Exception
{
    public EmailDeliveryException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
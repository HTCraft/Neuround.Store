using System.ComponentModel.DataAnnotations;

namespace Neuround.Store.Api.Configuration;

public class EmailVerificationOptions : IValidatableObject
{
    public const string SectionName = "EmailVerification";

    [Required]
    public string HmacKey { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CodeLifetimeMinutes { get; set; } = 30;

    [Range(1, int.MaxValue)]
    public int MaxAttempts { get; set; } = 5;

    public IEnumerable<ValidationResult> Validate(
    ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(HmacKey))
        {
            yield return new ValidationResult(
                "Email verification HMAC key is required.",
                [nameof(HmacKey)]);

            yield break;
        }

        byte[]? keyBytes = null;
        var isValidBase64 = true;

        try
        {
            keyBytes = Convert.FromBase64String(HmacKey);
        }
        catch (FormatException)
        {
            isValidBase64 = false;
        }

        if (!isValidBase64)
        {
            yield return new ValidationResult(
                "Email verification HMAC key must be valid Base64.",
                [nameof(HmacKey)]);

            yield break;
        }

        if (keyBytes!.Length < 32)
        {
            yield return new ValidationResult(
                "Email verification HMAC key must contain at least 32 bytes.",
                [nameof(HmacKey)]);
        }
    }
}
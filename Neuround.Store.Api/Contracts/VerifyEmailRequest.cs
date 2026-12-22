using System.ComponentModel.DataAnnotations;

namespace Neuround.Store.Api.Contracts;

public class VerifyEmailRequest
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [RegularExpression(
        @"^\d{6}$",
        ErrorMessage = "Verification code must contain exactly 6 digits.")]
    public string Code { get; set; } = string.Empty;
}
using System.ComponentModel.DataAnnotations;
using Neuround.Store.Api.Common;

namespace Neuround.Store.Api.Contracts;

public class RegisterRequest
{
    [Required]
    [StringLength(255)]
    [CustomValidation(typeof(EmailValidator), nameof(EmailValidator.Validate))]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(64, MinimumLength = 8)]
    [RegularExpression(
        @"^[A-Za-z0-9_]+$",
        ErrorMessage = "Username can contain only Latin letters, digits and underscores.")]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string Password { get; set; } = string.Empty;
}
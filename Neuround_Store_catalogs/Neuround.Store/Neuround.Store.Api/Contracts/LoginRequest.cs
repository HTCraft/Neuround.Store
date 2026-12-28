using System.ComponentModel.DataAnnotations;
using Neuround.Store.Api.Common;

namespace Neuround.Store.Api.Contracts;

public class LoginRequest
{
    [Required]
    [StringLength(255)]
    [CustomValidation(typeof(EmailValidator), nameof(EmailValidator.Validate))]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string Password { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace Neuround.Store.Api.Contracts;

public class ChangePasswordRequest
{
    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; set; } = string.Empty;
}
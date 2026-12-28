using System.ComponentModel.DataAnnotations;

namespace Neuround.Store.Api.Contracts;

public class UpdateUserNameRequest
{
    [Required]
    [StringLength(64, MinimumLength = 8)]
    [RegularExpression(
        @"^[A-Za-z0-9_]+$",
        ErrorMessage = "Username can contain only Latin letters, digits and underscores.")]
    public string UserName { get; set; } = string.Empty;
}

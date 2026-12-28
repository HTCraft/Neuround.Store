using System.ComponentModel.DataAnnotations;

namespace Neuround.Store.Api.Contracts;

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
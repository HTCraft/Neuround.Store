namespace Neuround.Store.Api.Contracts;

public class RegisterResponse
{
    public Guid UserId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public bool IsEmailVerified { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
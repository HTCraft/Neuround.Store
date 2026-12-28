
namespace Neuround.Store.Api.Entities;

public class EmailVerificationCode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserAccountId { get; set; }

    public UserAccount UserAccount { get; set; } = null!;

    // HMAC of the verification code, never the plain code.
    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }

    public int Attempts { get; set; } = 0;
}

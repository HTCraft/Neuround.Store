namespace Neuround.Store.Api.Contracts;

public class VerifyEmailResponse
{
    public bool IsEmailVerified { get; set; }

    public string Message { get; set; } = string.Empty;
}
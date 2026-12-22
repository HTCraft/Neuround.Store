namespace Neuround.Store.Api.Services;

public enum EmailVerificationResult
{
    Success,
    InvalidCode,
    Expired,
    AttemptsExceeded,
    AlreadyVerified,
    UserNotFound,
    NoActiveCode
}
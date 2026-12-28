
using System.Text.Json;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Neuround.Store.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly RegistrationService _registrationService;
    private readonly EmailVerificationService _emailVerificationService;
    private readonly AuthenticationService _authenticationService;
    private readonly RefreshTokenService _refreshTokenService;
    private readonly IAuditLogger _auditLogger;

    public AuthController(
        RegistrationService registrationService,
        EmailVerificationService emailVerificationService,
        AuthenticationService authenticationService,
        RefreshTokenService refreshTokenService,
        IAuditLogger auditLogger)
    {
        _registrationService = registrationService;
        _emailVerificationService = emailVerificationService;
        _authenticationService = authenticationService;
        _refreshTokenService = refreshTokenService;
        _auditLogger = auditLogger;
    }

    [EnableRateLimiting("Registration")]
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        RegisterResponse response;

        try
        {
            response = await _registrationService.RegisterAsync(
                request,
                cancellationToken);
        }
        catch (RegistrationConflictException exception)
        {
            await WriteAuditAsync(
                "Authentication.Register",
                "Failure",
                metadata: new { Reason = "RegistrationConflict" });

            return Conflict(new
            {
                message = exception.Message
            });
        }

        await WriteAuditAsync(
            "Authentication.Register",
            "Success",
            response.UserId,
            actorUserId: response.UserId);

        try
        {
            await _emailVerificationService.SendVerificationCodeAsync(
                response.UserId,
                response.Email,
                cancellationToken);

            await WriteAuditAsync(
                "Authentication.SendVerificationCode",
                "Success",
                response.UserId,
                actorUserId: response.UserId);

            return Accepted(response);
        }
        catch (EmailDeliveryException)
        {
            await WriteAuditAsync(
                "Authentication.SendVerificationCode",
                "Failure",
                response.UserId,
                new { Reason = "EmailDeliveryFailed" },
                actorUserId: response.UserId);

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "Your account was created, but the verification email could not be sent. Please request a new code."
                });
        }
    }

    [EnableRateLimiting("VerifyEmail")]
    [HttpPost("verify-email")]
    [ProducesResponseType(typeof(VerifyEmailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _emailVerificationService.VerifyCodeAsync(
            request.UserId,
            request.Code,
            cancellationToken);

        switch (result)
        {
            case EmailVerificationResult.Success:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "Success",
                    request.UserId,
                    actorUserId: request.UserId);

                return Ok(new VerifyEmailResponse
                {
                    IsEmailVerified = true,
                    Message = "Email address successfully verified."
                });

            case EmailVerificationResult.AlreadyVerified:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "AlreadyVerified",
                    request.UserId,
                    actorUserId: request.UserId);

                return Ok(new VerifyEmailResponse
                {
                    IsEmailVerified = true,
                    Message = "Email address is already verified."
                });

            case EmailVerificationResult.UserNotFound:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "Failure",
                    request.UserId,
                    new { Reason = "UserNotFound" });

                return NotFound(new
                {
                    message = "User account was not found."
                });

            case EmailVerificationResult.Expired:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "Failure",
                    request.UserId,
                    new { Reason = "CodeExpired" },
                    actorUserId: request.UserId);

                return BadRequest(new
                {
                    message = "Verification code has expired."
                });

            case EmailVerificationResult.AttemptsExceeded:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "Failure",
                    request.UserId,
                    new { Reason = "AttemptsExceeded" },
                    actorUserId: request.UserId);

                return BadRequest(new
                {
                    message = "Maximum verification attempts exceeded. Request a new code."
                });

            case EmailVerificationResult.NoActiveCode:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "Failure",
                    request.UserId,
                    new { Reason = "NoActiveCode" },
                    actorUserId: request.UserId);

                return BadRequest(new
                {
                    message = "No active verification code found."
                });

            default:
                await WriteAuditAsync(
                    "Authentication.VerifyEmail",
                    "Failure",
                    request.UserId,
                    new { Reason = "InvalidCode" },
                    actorUserId: request.UserId);

                return BadRequest(new
                {
                    message = "Invalid verification code."
                });
        }
    }

    [EnableRateLimiting("ResendCode")]
    [HttpPost("resend-code")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ResendVerificationCode(
        [FromBody] ResendVerificationCodeRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _emailVerificationService.ResendVerificationCodeAsync(
                request.UserId,
                cancellationToken);

            await WriteAuditAsync(
                "Authentication.ResendCode",
                "Processed",
                request.UserId);

            return Accepted(new
            {
                message = "If the account exists and requires verification, a new code will be sent."
            });
        }
        catch (EmailDeliveryException)
        {
            await WriteAuditAsync(
                "Authentication.ResendCode",
                "Failure",
                request.UserId,
                new { Reason = "EmailDeliveryFailed" });

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "The verification email could not be sent. Please try again later."
                });
        }
    }

    [EnableRateLimiting("Login")]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _authenticationService.LoginAsync(
                request,
                cancellationToken);

            if (response is null)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password."
                });
            }

            return Ok(response);
        }
        catch (EmailNotVerifiedException)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new
                {
                    message = "Please verify your email address before logging in."
                });
        }
    }

    [EnableRateLimiting("Refresh")]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(RefreshResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.RefreshAsync(
            request,
            cancellationToken);

        if (response is null)
        {
            return Unauthorized(new
            {
                message = "Invalid or expired refresh token."
            });
        }

        return Ok(response);
    }

    [EnableRateLimiting("Refresh")]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _refreshTokenService.RevokeFamilyAsync(
            request.RefreshToken,
            cancellationToken);

        if (!result)
        {
            await WriteAuditAsync(
                "Authentication.Logout",
                "Failure",
                metadata: new { Reason = "InvalidRefreshToken" });

            return Unauthorized(new
            {
                message = "Invalid refresh token."
            });
        }

        await WriteAuditAsync(
            "Authentication.Logout",
            "Success",
            entityType: "RefreshTokenFamily");

        return Ok(new
        {
            message = "Successfully logged out."
        });
    }

    private Task WriteAuditAsync(
        string action,
        string result,
        Guid? entityId = null,
        object? metadata = null,
        string entityType = "UserAccount",
        Guid? actorUserId = null)
    {
        return _auditLogger.WriteLogAsync(new AuditLogEntry
        {
            Action = action,
            Result = result,
            EntityType = entityType,
            EntityId = entityId?.ToString(),
            Metadata = metadata is null
                ? null
                : JsonSerializer.Serialize(metadata),
            ActorUserId = actorUserId
        });
    }
}

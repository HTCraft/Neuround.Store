using Neuround.Store.Api.Contracts;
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

    public AuthController(
        RegistrationService registrationService,
        EmailVerificationService emailVerificationService,
        AuthenticationService authenticationService,
        RefreshTokenService refreshTokenService)
    {
        _registrationService = registrationService;
        _emailVerificationService = emailVerificationService;
        _authenticationService = authenticationService;
        _refreshTokenService = refreshTokenService;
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
        try
        {
            var response = await _registrationService.RegisterAsync(
                request,
                cancellationToken);

            await _emailVerificationService.SendVerificationCodeAsync(
                response.UserId,
                response.Email,
                cancellationToken);

            return Accepted(response);
        }
        catch (EmailDeliveryException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "Your account was created, but the verification email could not be sent. Please request a new code."
                });
        }
        catch (RegistrationConflictException exception)
        {
            return Conflict(new
            {
                message = exception.Message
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
                return Ok(new VerifyEmailResponse
                {
                    IsEmailVerified = true,
                    Message = "Email address successfully verified."
                });

            case EmailVerificationResult.AlreadyVerified:
                return Ok(new VerifyEmailResponse
                {
                    IsEmailVerified = true,
                    Message = "Email address is already verified."
                });

            case EmailVerificationResult.UserNotFound:
                return NotFound(new
                {
                    message = "User account was not found."
                });

            case EmailVerificationResult.Expired:
                return BadRequest(new
                {
                    message = "Verification code has expired."
                });

            case EmailVerificationResult.AttemptsExceeded:
                return BadRequest(new
                {
                    message = "Maximum verification attempts exceeded. Request a new code."
                });

            case EmailVerificationResult.NoActiveCode:
                return BadRequest(new
                {
                    message = "No active verification code found."
                });

            default:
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

            return Accepted(new
            {
                message = "If the account exists and requires verification, a new code will be sent."
            });
        }
        catch (EmailDeliveryException)
        {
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
            return Unauthorized(new
            {
                message = "Invalid refresh token."
            });
        }

        return Ok(new
        {
            message = "Successfully logged out."
        });
    }
}

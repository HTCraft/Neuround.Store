using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Neuround.Store.Api.Authorization;

namespace Neuround.Store.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly CurrentUserService _currentUserService;
    private readonly AccountManagementService _accountManagementService;

    public AccountController(
        CurrentUserService currentUserService,
        AccountManagementService accountManagementService)
    {
        _currentUserService = currentUserService;
        _accountManagementService = accountManagementService;
    }

    [HttpGet("me")]
    [PermissionAuthorize(PermissionNames.AccountRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentUser(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new
            {
                message = "The access token does not contain a valid user identifier."
            });
        }

        var user = await _currentUserService.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            return NotFound(new
            {
                message = "User account was not found."
            });
        }

        return Ok(user);
    }

    [HttpPut("username")]
    [PermissionAuthorize(PermissionNames.AccountRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateUserName(
        UpdateUserNameRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new
            {
                message = "The access token does not contain a valid user identifier."
            });
        }

        var result = await _accountManagementService.UpdateUserNameAsync(
            userId,
            request,
            cancellationToken);

        return result switch
        {
            UpdateUserNameResult.Success => Ok(new
            {
                message = "Username updated successfully."
            }),

            UpdateUserNameResult.UserNotFound => NotFound(new
            {
                message = "User account was not found."
            }),

            UpdateUserNameResult.UserNameAlreadyTaken => Conflict(new
            {
                message = "Username is already taken."
            }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPut("password")]
    [PermissionAuthorize(PermissionNames.AccountRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new
            {
                message = "The access token does not contain a valid user identifier."
            });
        }

        var result = await _accountManagementService.ChangePasswordAsync(
            userId,
            request,
            cancellationToken);

        return result switch
        {
            ChangePasswordResult.Success => Ok(new
            {
                message = "Password changed successfully."
            }),

            ChangePasswordResult.UserNotFound => NotFound(new
            {
                message = "User account was not found."
            }),

            ChangePasswordResult.InvalidCurrentPassword => Unauthorized(new
            {
                message = "Current password is incorrect."
            }),

            ChangePasswordResult.NewPasswordMustBeDifferent => BadRequest(new
            {
                message = "New password must be different from the current password."
            }),

            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdValue = User.FindFirstValue(
            JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(userIdValue, out userId);
    }
}
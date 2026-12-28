
using System.IdentityModel.Tokens.Jwt;
using Neuround.Store.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Authorization;

public sealed class PermissionAuthorizationHandler
    : AuthorizationHandler<PermissionRequirement>
{
    private static readonly Guid AdministratorRoleId =
        Guid.Parse("10000000-0000-0000-0000-000000000001");

    private readonly NeuroundStoreDbContext _dbContext;

    public PermissionAuthorizationHandler(
        NeuroundStoreDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userIdValue = context.User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return;
        }

        var normalizedPermission =
            requirement.Permission.ToUpperInvariant();

        // System Administrator has unrestricted access.
        var isAdministrator = await _dbContext.UserRoles
            .AsNoTracking()
            .AnyAsync(userRole =>
                userRole.UserId == userId &&
                userRole.RoleId == AdministratorRoleId &&
                userRole.Role.IsSystem);

        if (isAdministrator)
        {
            context.Succeed(requirement);
            return;
        }

        // Check the user's effective permissions through assigned roles.
        var hasPermission = await _dbContext.UserRoles
            .AsNoTracking()
            .AnyAsync(userRole =>
                userRole.UserId == userId &&
                userRole.Role.RolePermissions.Any(rolePermission =>
                    rolePermission.Permission.NormalizedName ==
                    normalizedPermission));

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}

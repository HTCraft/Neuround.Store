using Microsoft.AspNetCore.Authorization;

namespace Neuround.Store.Api.Authorization;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Method,
    AllowMultiple = true,
    Inherited = true)]
public sealed class PermissionAuthorizeAttribute
    : AuthorizeAttribute
{
    public PermissionAuthorizeAttribute(string permission)
    {
        if (string.IsNullOrWhiteSpace(permission))
        {
            throw new ArgumentException(
                "Permission cannot be empty.",
                nameof(permission));
        }

        Policy = PermissionPolicyProvider.PolicyPrefix + permission;
    }
}
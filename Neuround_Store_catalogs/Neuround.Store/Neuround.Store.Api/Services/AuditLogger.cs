
using System.IdentityModel.Tokens.Jwt;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Services;

public class AuditLogger : IAuditLogger
{
    private readonly NeuroundStoreDbContext _dbContext;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditLogger(
        NeuroundStoreDbContext dbContext,
        IHttpContextAccessor httpContextAccessor)
    {
        _dbContext = dbContext;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task WriteLogAsync(AuditLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var httpContext = _httpContextAccessor.HttpContext;

        // Determine the actor from the authenticated user
        // only when ActorUserId was not explicitly provided.
        if (entry.ActorUserId == null && httpContext?.User.Identity?.IsAuthenticated == true)
        {
            var userIdValue = httpContext.User
                .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (Guid.TryParse(userIdValue, out var userId))
            {
                entry.ActorUserId = userId;
            }
        }

        // Capture the actor's roles at the time of the event.
        if (entry.ActorUserId.HasValue &&
            string.IsNullOrWhiteSpace(entry.ActorRole))
        {
            var roles = await _dbContext.UserRoles
                .AsNoTracking()
                .Where(userRole =>
                    userRole.UserId == entry.ActorUserId.Value)
                .Select(userRole => userRole.Role.Name)
                .ToListAsync();

            entry.ActorRole = roles.Count > 0
                ? string.Join(", ", roles)
                : null;
        }

        // Capture HTTP request information when available.
        if (httpContext != null)
        {
            entry.IpAddress ??=
                httpContext.Connection.RemoteIpAddress?.ToString();

            entry.UserAgent ??=
                httpContext.Request.Headers["User-Agent"].ToString();

            entry.CorrelationId ??=
                httpContext.TraceIdentifier;
        }

        if (entry.OccurredAtUtc == default)
        {
            entry.OccurredAtUtc = DateTime.UtcNow;
        }

        await _dbContext.AuditLogs.AddAsync(entry);

        await _dbContext.SaveChangesAsync();
    }
}

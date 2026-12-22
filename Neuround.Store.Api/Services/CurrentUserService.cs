using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Services;

public class CurrentUserService
{
    private readonly NeuroundStoreDbContext _dbContext;

    public CurrentUserService(NeuroundStoreDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CurrentUserResponse?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.UserAccounts
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new CurrentUserResponse
            {
                UserId = user.Id,
                Email = user.Email,
                UserName = user.UserName,
                IsEmailVerified = user.IsEmailVerified,
                CreatedAtUtc = user.CreatedAtUtc,
                LastLoginAtUtc = user.LastLoginAtUtc
            })
            .SingleOrDefaultAsync(cancellationToken);
    }
}

using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Neuround.Store.Api.Services;

public class AccountManagementService
{
    private readonly NeuroundStoreDbContext _dbContext;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;

    public AccountManagementService(
        NeuroundStoreDbContext dbContext,
        IPasswordHasher<UserAccount> passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<UpdateUserNameResult> UpdateUserNameAsync(
        Guid userId,
        UpdateUserNameRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                x => x.Id == userId,
                cancellationToken);

        if (user is null)
            return UpdateUserNameResult.UserNotFound;

        var userName = request.UserName.Trim();
        var normalizedUserName = userName.ToUpperInvariant();

        if (user.NormalizedUserName == normalizedUserName)
            return UpdateUserNameResult.Success;

        var userNameExists = await _dbContext.UserAccounts
            .AnyAsync(
                x => x.Id != userId &&
                     x.NormalizedUserName == normalizedUserName,
                cancellationToken);

        if (userNameExists)
            return UpdateUserNameResult.UserNameAlreadyTaken;

        user.UserName = userName;
        user.NormalizedUserName = normalizedUserName;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sqlException
                  && (sqlException.Number == 2601 || sqlException.Number == 2627))
        {
            return UpdateUserNameResult.UserNameAlreadyTaken;
        }

        return UpdateUserNameResult.Success;
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(
                x => x.Id == userId,
                cancellationToken);

        if (user is null)
            return ChangePasswordResult.UserNotFound;

        var currentPasswordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.CurrentPassword);

        if (currentPasswordResult == PasswordVerificationResult.Failed)
            return ChangePasswordResult.InvalidCurrentPassword;

        var newPasswordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.NewPassword);

        if (newPasswordResult != PasswordVerificationResult.Failed)
            return ChangePasswordResult.NewPasswordMustBeDifferent;

        var now = DateTime.UtcNow;

        var activeRefreshTokens = await _dbContext.RefreshTokens
            .Where(token =>
                token.UserId == userId &&
                token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var refreshToken in activeRefreshTokens)
        {
            refreshToken.RevokedAtUtc = now;
        }

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.NewPassword);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return ChangePasswordResult.Success;
    }
}

public enum UpdateUserNameResult
{
    Success,
    UserNotFound,
    UserNameAlreadyTaken
}

public enum ChangePasswordResult
{
    Success,
    UserNotFound,
    InvalidCurrentPassword,
    NewPasswordMustBeDifferent
}

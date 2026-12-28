
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Entities;

namespace Neuround.Store.Api.Services;

public class RegistrationService
{
    private readonly NeuroundStoreDbContext _dbContext;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;

    public RegistrationService(
        NeuroundStoreDbContext dbContext,
        IPasswordHasher<UserAccount> passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var normalizedUserName = NormalizeUserName(request.UserName);

        var emailExists = await _dbContext.UserAccounts
            .IgnoreQueryFilters()
            .AnyAsync(
                user => user.NormalizedEmail == normalizedEmail,
                cancellationToken);

        var userNameExists = await _dbContext.UserAccounts
            .IgnoreQueryFilters()
            .AnyAsync(
                user => user.NormalizedUserName == normalizedUserName,
                cancellationToken);

        if (emailExists || userNameExists)
        {
            throw new RegistrationConflictException(
                "Email or username is already registered.");
        }

        var user = new UserAccount
        {
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            UserName = request.UserName.Trim(),
            NormalizedUserName = normalizedUserName,
            IsEmailVerified = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        _dbContext.UserAccounts.Add(user);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sqlException
                  && (sqlException.Number == 2601 ||
                      sqlException.Number == 2627))
        {
            _dbContext.Entry(user).State = EntityState.Detached;
            throw new RegistrationConflictException(
                "Email or username is already registered.");
        }

        return new RegisterResponse
        {
            UserId = user.Id,
            Email = user.Email,
            UserName = user.UserName,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAtUtc = user.CreatedAtUtc
        };
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToUpperInvariant();
    }

    private static string NormalizeUserName(string userName)
    {
        return userName.Trim().ToUpperInvariant();
    }
}

public class RegistrationConflictException : Exception
{
    public RegistrationConflictException(string message)
        : base(message)
    {
    }
}


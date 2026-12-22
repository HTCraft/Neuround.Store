using Neuround.Store.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Data;

public class NeuroundStoreDbContext : DbContext
{
    public NeuroundStoreDbContext(DbContextOptions<NeuroundStoreDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<EmailVerificationCode> EmailVerificationCodes
        => Set<EmailVerificationCode>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(user => user.Id);

            entity.Property(user => user.Email)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(user => user.NormalizedEmail)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(user => user.UserName)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(user => user.NormalizedUserName)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(user => user.PasswordHash)
                .IsRequired();

            entity.Property(user => user.FailedLoginAttempts)
                .IsRequired()
                .HasDefaultValue(0);

            entity.Property(user => user.LockoutEndUtc)
                .IsRequired(false);

            entity.HasIndex(user => user.NormalizedEmail)
                .IsUnique();

            entity.HasIndex(user => user.NormalizedUserName)
                .IsUnique();
        });

        modelBuilder.Entity<EmailVerificationCode>(entity =>
        {
            entity.HasKey(code => code.Id);

            entity.Property(code => code.CodeHash)
                .IsRequired()
                .HasMaxLength(128);

            entity.Property(code => code.CreatedAtUtc)
                .IsRequired();

            entity.Property(code => code.ExpiresAtUtc)
                .IsRequired();

            entity.Property(code => code.Attempts)
                .IsRequired()
                .HasDefaultValue(0);

            entity.HasOne(code => code.UserAccount)
                .WithMany(user => user.EmailVerificationCodes)
                .HasForeignKey(code => code.UserAccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(code => code.UserAccountId);

            entity.HasIndex(code => code.ExpiresAtUtc);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {

            entity.HasKey(token => token.Id);

            entity.Property(token => token.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(token => token.FamilyId)
                .IsRequired();

            entity.Property(token => token.CreatedAtUtc)
                .IsRequired();

            entity.Property(token => token.ExpiresAtUtc)
                .IsRequired();

            entity.Property(token => token.RevokedAtUtc)
                .IsRequired(false);

            entity.HasOne(token => token.UserAccount)
                .WithMany(user => user.RefreshTokens)
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(token => token.ReplacedByToken)
                .WithMany()
                .HasForeignKey(token => token.ReplacedByTokenId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(token => token.TokenHash)
                .IsUnique();

            entity.HasIndex(token => token.FamilyId);

            entity.HasIndex(token => token.UserId);

            entity.HasIndex(token => token.ExpiresAtUtc);
        });
    }
}
using Neuround.Store.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Neuround.Store.Api.Inventory;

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

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<AuditLogEntry> AuditLogs => Set<AuditLogEntry>();

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MeasureUnit> MeasureUnits => Set<MeasureUnit>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<SerialNumber> SerialNumbers => Set<SerialNumber>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StorageCell> StorageCells => Set<StorageCell>();
    public DbSet<Counterparty> Counterparties => Set<Counterparty>();
    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();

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

            entity.Property(user => user.DeletedAtUtc)
                .IsRequired(false);

            entity.HasQueryFilter(user => user.DeletedAtUtc == null);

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

            entity.HasQueryFilter(code => code.UserAccount.DeletedAtUtc == null);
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

            entity.HasQueryFilter(token => token.UserAccount.DeletedAtUtc == null);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(role => role.Id);

            entity.Property(role => role.Name)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(role => role.NormalizedName)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(role => role.Description)
                .HasMaxLength(256);

            entity.Property(role => role.IsSystem)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(role => role.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(role => role.NormalizedName)
                .IsUnique();
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(permission => permission.Id);

            entity.Property(permission => permission.Name)
                .IsRequired()
                .HasMaxLength(128);

            entity.Property(permission => permission.NormalizedName)
                .IsRequired()
                .HasMaxLength(128);

            entity.Property(permission => permission.Description)
                .HasMaxLength(256);

            entity.Property(permission => permission.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(permission => permission.NormalizedName)
                .IsUnique();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(userRole => new
            {
                userRole.UserId,
                userRole.RoleId
            });

            entity.Property(userRole => userRole.AssignedAtUtc)
                .IsRequired();

            entity.HasOne(userRole => userRole.UserAccount)
                .WithMany(user => user.UserRoles)
                .HasForeignKey(userRole => userRole.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(userRole => userRole.Role)
                .WithMany(role => role.UserRoles)
                .HasForeignKey(userRole => userRole.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(userRole => userRole.RoleId);

            entity.HasIndex(userRole => userRole.AssignedByUserId);

            entity.HasQueryFilter(userRole => userRole.UserAccount.DeletedAtUtc == null);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(rolePermission => new
            {
                rolePermission.RoleId,
                rolePermission.PermissionId
            });

            entity.Property(rolePermission => rolePermission.AssignedAtUtc)
                .IsRequired();

            entity.HasOne(rolePermission => rolePermission.Role)
                .WithMany(role => role.RolePermissions)
                .HasForeignKey(rolePermission => rolePermission.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rolePermission => rolePermission.Permission)
                .WithMany(permission => permission.RolePermissions)
                .HasForeignKey(rolePermission => rolePermission.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(rolePermission => rolePermission.PermissionId);
        });

        modelBuilder.Entity<AuditLogEntry>(entity =>
        {
            entity.ToTable("AuditLogs", t => t.HasTrigger("TR_AuditLogs_AppendOnly"));
            entity.HasKey(audit => audit.Id);

            entity.Property(audit => audit.ActorRole)
                .HasMaxLength(128);

            entity.Property(audit => audit.Action)
                .IsRequired()
                .HasMaxLength(128);

            entity.Property(audit => audit.EntityType)
                .HasMaxLength(128);

            entity.Property(audit => audit.EntityId)
                .HasMaxLength(256);

            entity.Property(audit => audit.OldValues)
                .HasColumnType("nvarchar(max)");

            entity.Property(audit => audit.NewValues)
                .HasColumnType("nvarchar(max)");

            entity.Property(audit => audit.Result)
                .IsRequired()
                .HasMaxLength(32);

            entity.Property(audit => audit.OccurredAtUtc)
                .IsRequired();

            entity.Property(audit => audit.IpAddress)
                .HasMaxLength(45);

            entity.Property(audit => audit.UserAgent)
                .HasMaxLength(1024);

            entity.Property(audit => audit.CorrelationId)
                .HasMaxLength(128);

            entity.Property(audit => audit.Metadata)
                .HasColumnType("nvarchar(max)");

            entity.HasOne(audit => audit.ActorUser)
                .WithMany()
                .HasForeignKey(audit => audit.ActorUserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(audit => audit.ActorUserId);

            entity.HasIndex(audit => audit.OccurredAtUtc);

            entity.HasIndex(audit => audit.Action);

            entity.HasIndex(audit => audit.CorrelationId);
        });

        RolePermissionSeeder.Seed(modelBuilder);

        // в конце OnModelCreating:
        modelBuilder.ConfigureInventory();
    }
}

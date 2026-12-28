
using Neuround.Store.Api.Entities;
using Neuround.Store.Api.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Data;

public static class RolePermissionSeeder
{
    private static readonly DateTime SeedDate =
        new(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

    // Fixed IDs of system roles.
    private static readonly Guid AdministratorId =
        Guid.Parse("10000000-0000-0000-0000-000000000001");

    private static readonly Guid UserId =
        Guid.Parse("10000000-0000-0000-0000-000000000002");

    private static readonly Guid ModeratorId =
        Guid.Parse("10000000-0000-0000-0000-000000000003");

    private static readonly Guid SupportId =
        Guid.Parse("10000000-0000-0000-0000-000000000004");

    private static readonly Guid OperatorId =
        Guid.Parse("10000000-0000-0000-0000-000000000005");

    private static readonly Guid ManagerId =
        Guid.Parse("10000000-0000-0000-0000-000000000006");

    private static readonly Guid AccountantId =
        Guid.Parse("10000000-0000-0000-0000-000000000007");

    private static readonly Guid AuditorId =
        Guid.Parse("10000000-0000-0000-0000-000000000008");

    // Permission IDs.
    private static readonly Guid AccountRead =
        Guid.Parse("20000000-0000-0000-0000-000000000001");

    private static readonly Guid AccountUpdate =
        Guid.Parse("20000000-0000-0000-0000-000000000002");

    private static readonly Guid AccountChangePassword =
        Guid.Parse("20000000-0000-0000-0000-000000000003");

    private static readonly Guid UsersRead =
        Guid.Parse("20000000-0000-0000-0000-000000000004");

    private static readonly Guid UsersBlock =
        Guid.Parse("20000000-0000-0000-0000-000000000005");

    private static readonly Guid UsersUnblock =
        Guid.Parse("20000000-0000-0000-0000-000000000006");

    private static readonly Guid UsersManageRoles =
        Guid.Parse("20000000-0000-0000-0000-000000000007");

    private static readonly Guid ContentRead =
        Guid.Parse("20000000-0000-0000-0000-000000000008");

    private static readonly Guid ContentModerate =
        Guid.Parse("20000000-0000-0000-0000-000000000009");

    private static readonly Guid SupportRead =
        Guid.Parse("20000000-0000-0000-0000-000000000010");

    private static readonly Guid SupportUpdate =
        Guid.Parse("20000000-0000-0000-0000-000000000011");

    private static readonly Guid OperationsRead =
        Guid.Parse("20000000-0000-0000-0000-000000000012");

    private static readonly Guid OperationsExecute =
        Guid.Parse("20000000-0000-0000-0000-000000000013");

    private static readonly Guid WorkflowsRead =
        Guid.Parse("20000000-0000-0000-0000-000000000014");

    private static readonly Guid WorkflowsCreate =
        Guid.Parse("20000000-0000-0000-0000-000000000015");

    private static readonly Guid WorkflowsUpdate =
        Guid.Parse("20000000-0000-0000-0000-000000000016");

    private static readonly Guid FinanceRead =
        Guid.Parse("20000000-0000-0000-0000-000000000017");

    private static readonly Guid FinanceCreate =
        Guid.Parse("20000000-0000-0000-0000-000000000018");

    private static readonly Guid FinanceUpdate =
        Guid.Parse("20000000-0000-0000-0000-000000000019");

    private static readonly Guid AuditLogsRead =
        Guid.Parse("20000000-0000-0000-0000-000000000020");

    private static readonly Guid CatalogView =
        Guid.Parse("20000000-0000-0000-0000-000000000021");

    private static readonly Guid CatalogManage =
        Guid.Parse("20000000-0000-0000-0000-000000000022");

    private static readonly Guid StockView =
        Guid.Parse("20000000-0000-0000-0000-000000000023");

    private static readonly Guid DocumentsView =
        Guid.Parse("20000000-0000-0000-0000-000000000024");

    private static readonly Guid DocumentsEdit =
        Guid.Parse("20000000-0000-0000-0000-000000000025");

    private static readonly Guid DocumentsPost =
        Guid.Parse("20000000-0000-0000-0000-000000000026");

    private static readonly Guid DocumentsCancel =
        Guid.Parse("20000000-0000-0000-0000-000000000027");

    private static readonly Role[] Roles =
    [
        new()
        {
            Id = AdministratorId,
            Name = "Administrator",
            NormalizedName = "ADMINISTRATOR",
            Description = "Full system administration.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = UserId,
            Name = "User",
            NormalizedName = "USER",
            Description = "Standard user account.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = ModeratorId,
            Name = "Moderator",
            NormalizedName = "MODERATOR",
            Description = "User and content moderation.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = SupportId,
            Name = "Support",
            NormalizedName = "SUPPORT",
            Description = "User support operations.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = OperatorId,
            Name = "Operator",
            NormalizedName = "OPERATOR",
            Description = "Operational system activities.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = ManagerId,
            Name = "Manager",
            NormalizedName = "MANAGER",
            Description = "Workflow management.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = AccountantId,
            Name = "Accountant",
            NormalizedName = "ACCOUNTANT",
            Description = "Financial and accounting operations.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        },
        new()
        {
            Id = AuditorId,
            Name = "Auditor",
            NormalizedName = "AUDITOR",
            Description = "Read-only access to audit records.",
            IsSystem = true,
            CreatedAtUtc = SeedDate
        }
    ];

    private static readonly Permission[] Permissions =
    [
        CreatePermission(AccountRead, "Account.Read", "Read account information."),
        CreatePermission(AccountUpdate, "Account.Update", "Update account information."),
        CreatePermission(AccountChangePassword, "Account.ChangePassword", "Change account password."),

        CreatePermission(UsersRead, "Users.Read", "Read user information."),
        CreatePermission(UsersBlock, "Users.Block", "Block user accounts."),
        CreatePermission(UsersUnblock, "Users.Unblock", "Unblock user accounts."),
        CreatePermission(UsersManageRoles, "Users.ManageRoles", "Manage user roles."),

        CreatePermission(ContentRead, "Content.Read", "Read content."),
        CreatePermission(ContentModerate, "Content.Moderate", "Moderate content."),

        CreatePermission(SupportRead, "Support.Read", "Read support requests."),
        CreatePermission(SupportUpdate, "Support.Update", "Update support requests."),

        CreatePermission(OperationsRead, "Operations.Read", "Read operational information."),
        CreatePermission(OperationsExecute, "Operations.Execute", "Execute operational actions."),

        CreatePermission(WorkflowsRead, "Workflows.Read", "Read workflows."),
        CreatePermission(WorkflowsCreate, "Workflows.Create", "Create workflows."),
        CreatePermission(WorkflowsUpdate, "Workflows.Update", "Update workflows."),

        CreatePermission(FinanceRead, "Finance.Read", "Read financial information."),
        CreatePermission(FinanceCreate, "Finance.Create", "Create financial records."),
        CreatePermission(FinanceUpdate, "Finance.Update", "Update financial records."),

        CreatePermission(AuditLogsRead, "AuditLogs.Read", "Read audit logs."),

        CreatePermission(CatalogView, InventoryPermissions.CatalogView, "Read catalogs."),
        CreatePermission(CatalogManage, InventoryPermissions.CatalogManage, "Manage catalogs."),
        CreatePermission(StockView, InventoryPermissions.StockView, "Read stock balances."),
        CreatePermission(DocumentsView, InventoryPermissions.DocumentsView, "Read stock documents."),
        CreatePermission(DocumentsEdit, InventoryPermissions.DocumentsEdit, "Edit stock documents."),
        CreatePermission(DocumentsPost, InventoryPermissions.DocumentsPost, "Post stock documents."),
        CreatePermission(DocumentsCancel, InventoryPermissions.DocumentsCancel, "Cancel stock documents.")
    ];


    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasData(Roles);

        modelBuilder.Entity<Permission>().HasData(Permissions);

        var rolePermissions = new List<RolePermission>();

        rolePermissions.AddRange(
            CreateRolePermissions(AdministratorId,
                AccountRead, AccountUpdate, AccountChangePassword,
                UsersRead, UsersBlock, UsersUnblock, UsersManageRoles,
                ContentRead, ContentModerate,
                SupportRead, SupportUpdate,
                OperationsRead, OperationsExecute,
                WorkflowsRead, WorkflowsCreate, WorkflowsUpdate,
                FinanceRead, FinanceCreate, FinanceUpdate,
                AuditLogsRead,
                CatalogView, StockView, DocumentsView, DocumentsEdit,
                CatalogManage, DocumentsPost, DocumentsCancel));

        rolePermissions.AddRange(
            CreateRolePermissions(UserId,
                AccountRead, AccountUpdate, AccountChangePassword));

        rolePermissions.AddRange(
            CreateRolePermissions(ModeratorId,
                UsersRead, UsersBlock, UsersUnblock,
                ContentRead, ContentModerate));

        rolePermissions.AddRange(
            CreateRolePermissions(SupportId,
                UsersRead, SupportRead, SupportUpdate));

        rolePermissions.AddRange(
            CreateRolePermissions(OperatorId,
                OperationsRead, OperationsExecute,
                CatalogView, StockView, DocumentsView, DocumentsEdit));

        rolePermissions.AddRange(
            CreateRolePermissions(ManagerId,
                WorkflowsRead, WorkflowsCreate, WorkflowsUpdate,
                CatalogView, StockView, DocumentsView, DocumentsEdit,
                CatalogManage, DocumentsPost, DocumentsCancel));

        rolePermissions.AddRange(
            CreateRolePermissions(AccountantId,
                FinanceRead, FinanceCreate, FinanceUpdate));

        rolePermissions.AddRange(
            CreateRolePermissions(AuditorId,
                AuditLogsRead, CatalogView, StockView, DocumentsView));

        modelBuilder.Entity<RolePermission>()
            .HasData(rolePermissions);
    }


    private static Permission CreatePermission(
        Guid id,
        string name,
        string description)
    {
        return new Permission
        {
            Id = id,
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Description = description,
            CreatedAtUtc = SeedDate
        };
    }

    private static RolePermission[] CreateRolePermissions(
        Guid roleId,
        params Guid[] permissionIds)
    {
        return permissionIds
            .Select(permissionId => new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionId,
                AssignedAtUtc = SeedDate
            })
            .ToArray();
    }
}

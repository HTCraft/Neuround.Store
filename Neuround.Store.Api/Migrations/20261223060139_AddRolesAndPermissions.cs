using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Neuround.Store.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRolesAndPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Permissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permissions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_RolePermissions_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolePermissions_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserRoles_UserAccounts_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "CreatedAtUtc", "Description", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read account information.", "Account.Read", "ACCOUNT.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Update account information.", "Account.Update", "ACCOUNT.UPDATE" },
                    { new Guid("20000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Change account password.", "Account.ChangePassword", "ACCOUNT.CHANGEPASSWORD" },
                    { new Guid("20000000-0000-0000-0000-000000000004"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read user information.", "Users.Read", "USERS.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000005"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Block user accounts.", "Users.Block", "USERS.BLOCK" },
                    { new Guid("20000000-0000-0000-0000-000000000006"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Unblock user accounts.", "Users.Unblock", "USERS.UNBLOCK" },
                    { new Guid("20000000-0000-0000-0000-000000000007"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Manage user roles.", "Users.ManageRoles", "USERS.MANAGEROLES" },
                    { new Guid("20000000-0000-0000-0000-000000000008"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read content.", "Content.Read", "CONTENT.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000009"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Moderate content.", "Content.Moderate", "CONTENT.MODERATE" },
                    { new Guid("20000000-0000-0000-0000-000000000010"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read support requests.", "Support.Read", "SUPPORT.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000011"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Update support requests.", "Support.Update", "SUPPORT.UPDATE" },
                    { new Guid("20000000-0000-0000-0000-000000000012"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read operational information.", "Operations.Read", "OPERATIONS.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000013"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Execute operational actions.", "Operations.Execute", "OPERATIONS.EXECUTE" },
                    { new Guid("20000000-0000-0000-0000-000000000014"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read workflows.", "Workflows.Read", "WORKFLOWS.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000015"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Create workflows.", "Workflows.Create", "WORKFLOWS.CREATE" },
                    { new Guid("20000000-0000-0000-0000-000000000016"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Update workflows.", "Workflows.Update", "WORKFLOWS.UPDATE" },
                    { new Guid("20000000-0000-0000-0000-000000000017"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read financial information.", "Finance.Read", "FINANCE.READ" },
                    { new Guid("20000000-0000-0000-0000-000000000018"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Create financial records.", "Finance.Create", "FINANCE.CREATE" },
                    { new Guid("20000000-0000-0000-0000-000000000019"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Update financial records.", "Finance.Update", "FINANCE.UPDATE" },
                    { new Guid("20000000-0000-0000-0000-000000000020"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read audit logs.", "AuditLogs.Read", "AUDITLOGS.READ" }
                });

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "CreatedAtUtc", "Description", "IsSystem", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Full system administration.", true, "Administrator", "ADMINISTRATOR" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Standard user account.", true, "User", "USER" },
                    { new Guid("10000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "User and content moderation.", true, "Moderator", "MODERATOR" },
                    { new Guid("10000000-0000-0000-0000-000000000004"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "User support operations.", true, "Support", "SUPPORT" },
                    { new Guid("10000000-0000-0000-0000-000000000005"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Operational system activities.", true, "Operator", "OPERATOR" },
                    { new Guid("10000000-0000-0000-0000-000000000006"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Workflow management.", true, "Manager", "MANAGER" },
                    { new Guid("10000000-0000-0000-0000-000000000007"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Financial and accounting operations.", true, "Accountant", "ACCOUNTANT" },
                    { new Guid("10000000-0000-0000-0000-000000000008"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc), "Read-only access to audit records.", true, "Auditor", "AUDITOR" }
                });

            migrationBuilder.InsertData(
                table: "RolePermissions",
                columns: new[] { "PermissionId", "RoleId", "AssignedAtUtc" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000003"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000004"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000005"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000006"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000007"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000008"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000009"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000010"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000011"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000012"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000013"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000014"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000015"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000016"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000017"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000018"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000019"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000020"), new Guid("10000000-0000-0000-0000-000000000001"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("10000000-0000-0000-0000-000000000002"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new Guid("10000000-0000-0000-0000-000000000002"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000003"), new Guid("10000000-0000-0000-0000-000000000002"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000004"), new Guid("10000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000005"), new Guid("10000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000006"), new Guid("10000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000008"), new Guid("10000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000009"), new Guid("10000000-0000-0000-0000-000000000003"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000004"), new Guid("10000000-0000-0000-0000-000000000004"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000010"), new Guid("10000000-0000-0000-0000-000000000004"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000011"), new Guid("10000000-0000-0000-0000-000000000004"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000012"), new Guid("10000000-0000-0000-0000-000000000005"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000013"), new Guid("10000000-0000-0000-0000-000000000005"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000014"), new Guid("10000000-0000-0000-0000-000000000006"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000015"), new Guid("10000000-0000-0000-0000-000000000006"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000016"), new Guid("10000000-0000-0000-0000-000000000006"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000017"), new Guid("10000000-0000-0000-0000-000000000007"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000018"), new Guid("10000000-0000-0000-0000-000000000007"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000019"), new Guid("10000000-0000-0000-0000-000000000007"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { new Guid("20000000-0000-0000-0000-000000000020"), new Guid("10000000-0000-0000-0000-000000000008"), new DateTime(2026, 12, 23, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_NormalizedName",
                table: "Permissions",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_PermissionId",
                table: "RolePermissions",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_NormalizedName",
                table: "Roles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_AssignedByUserId",
                table: "UserRoles",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                table: "UserRoles",
                column: "RoleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RolePermissions");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "Permissions");

            migrationBuilder.DropTable(
                name: "Roles");
        }
    }
}
